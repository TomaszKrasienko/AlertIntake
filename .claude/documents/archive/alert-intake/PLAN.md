# Alert intake: implementation plan

## Overview
- **Goal:** Capture every firing Alertmanager alert as exactly one open incident, without duplicates, acknowledging only after persisting.
- **Readiness today:** Missing — scaffold exists (net10.0, Api → Application reference, xUnit/Shouldly/NSubstitute test project), but no Application code, endpoint or API test project.
- **Approach:**
  - Application owns the logic: `AlertBatch` / `IncomingAlert` input, FluentValidation validators, `AlertIntakeService` (validator injected as `IValidator<AlertBatch>`).
  - In-memory repository is a logic-free singleton over `ConcurrentDictionary` (atomic `TryAdd` gives thread-safe dedup), marked `[ExcludeFromCodeCoverage]`, not unit tested (`architecture.md`).
  - No exceptions for control flow: the service returns `OneOf<IntakeResult, ErrorDto>` (`ErrorDto` carries a code; mapped with extension methods: `ValidationResult.ToErrorDto(...)` in Application, `ErrorDto.ToValidationProblem()` in Api); the endpoint checks it with `TryPickT1` and a plain `if` (`architecture.md`).
  - Api maps the Alertmanager webhook DTO to `AlertBatch`, enforces a body size limit, returns `202` after the service completes, `400` (with error `code`) on validation errors.
  - No authentication in this feature (out of scope, see business exploration).
  - `Incident` entity: private ctor + static `Create` with guard clauses, unit tested (`architecture.md`).
  - Tests: `GivenX_WhenY_ThenZ` names, AAA sections, shared setup in `#region Arrange` at the bottom; no DI or repository tests (`testing.md`).

## Architecture

```mermaid
flowchart LR
    AM[Alertmanager] -- "POST /alerts/alertmanager" --> EP[Api endpoint]
    EP -- "map DTO -> AlertBatch" --> S[AlertIntakeService]
    S -- "IValidator&lt;AlertBatch&gt;" --> V[AlertBatchValidator]
    S -- "invalid: ErrorDto (code)" --> EP
    EP -- 400 --> AM
    S -- "resolved: ignore" --> S
    S -- "firing: TryAdd" --> R[(InMemoryIncidentRepository\nsingleton, ConcurrentDictionary)]
    S -- IntakeResult --> EP
    EP -- 202 --> AM
```

## Steps

### Step 1: Input model and FluentValidation validators
**Goal:** Application-level alert input with validation rules for a single alert and for the whole batch.

`AlertIntake.Application.csproj` (modified): add `FluentValidation` 12.x and `FluentValidation.DependencyInjectionExtensions` 12.x.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Alerts/IncomingAlertValidatorTests.cs` (new)
```csharp
public sealed class IncomingAlertValidatorTests
{
    [Fact]
    public void GivenValidAlert_WhenValidate_ThenIsValid()
    {
        // Arrange
        var alert = ValidAlert();

        // Act
        var result = _sut.Validate(alert);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GivenBlankFingerprint_WhenValidate_ThenFingerprintError(string fingerprint)
    {
        // Arrange
        var alert = ValidAlert() with { Fingerprint = fingerprint };

        // Act
        var result = _sut.TestValidate(alert);

        // Assert
        result.ShouldHaveValidationErrorFor(a => a.Fingerprint)
            .WithErrorCode(AlertErrors.FingerprintRequiredCode);
    }

    [Fact]
    public void GivenFingerprintLongerThanLimit_WhenValidate_ThenFingerprintError()
    {
        // Arrange
        var alert = ValidAlert() with { Fingerprint = new string('a', IncomingAlertValidator.MaxFingerprintLength + 1) };

        // Act
        var result = _sut.TestValidate(alert);

        // Assert
        result.ShouldHaveValidationErrorFor(a => a.Fingerprint)
            .WithErrorCode(AlertErrors.FingerprintTooLongCode);
    }

    [Fact]
    public void GivenUndefinedStatus_WhenValidate_ThenStatusError()
    {
        // Arrange
        var alert = ValidAlert() with { Status = (AlertStatus)42 };

        // Act
        var result = _sut.TestValidate(alert);

        // Assert
        result.ShouldHaveValidationErrorFor(a => a.Status)
            .WithErrorCode(AlertErrors.StatusInvalidCode);
    }

    [Fact]
    public void GivenTooManyLabels_WhenValidate_ThenLabelsError()
    {
        // Arrange
        var labels = Enumerable.Range(0, IncomingAlertValidator.MaxLabels + 1).ToDictionary(i => $"k{i}", _ => "v");
        var alert = ValidAlert() with { Labels = labels };

        // Act
        var result = _sut.TestValidate(alert);

        // Assert
        result.ShouldHaveValidationErrorFor(a => a.Labels)
            .WithErrorCode(AlertErrors.LabelsOutOfLimitsCode);
    }

    [Fact]
    public void GivenAnnotationValueLongerThanLimit_WhenValidate_ThenAnnotationsError()
    {
        // Arrange
        var annotations = new Dictionary<string, string> { ["description"] = new('x', IncomingAlertValidator.MaxValueLength + 1) };
        var alert = ValidAlert() with { Annotations = annotations };

        // Act
        var result = _sut.TestValidate(alert);

        // Assert
        result.ShouldHaveValidationErrorFor(a => a.Annotations)
            .WithErrorCode(AlertErrors.AnnotationsOutOfLimitsCode);
    }

    #region Arrange

    private readonly IncomingAlertValidator _sut = new();

    private static IncomingAlert ValidAlert() =>
        new("abc123", AlertStatus.Firing,
            new Dictionary<string, string> { ["alertname"] = "High5xx" },
            new Dictionary<string, string>(),
            new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
            "http://prometheus/graph");

    #endregion
}
```

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Alerts/AlertBatchValidatorTests.cs` (new)
```csharp
public sealed class AlertBatchValidatorTests
{
    [Fact]
    public void GivenBatchWithValidAlerts_WhenValidate_ThenIsValid()
    {
        // Arrange
        var batch = new AlertBatch([Alert("a"), Alert("b")]);

        // Act
        var result = _sut.Validate(batch);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void GivenEmptyBatch_WhenValidate_ThenAlertsError()
    {
        // Arrange
        var batch = new AlertBatch([]);

        // Act
        var result = _sut.TestValidate(batch);

        // Assert
        result.ShouldHaveValidationErrorFor(b => b.Alerts)
            .WithErrorCode(AlertErrors.BatchEmptyCode);
    }

    [Fact]
    public void GivenBatchLargerThanLimit_WhenValidate_ThenAlertsError()
    {
        // Arrange
        var batch = new AlertBatch(Enumerable.Range(0, AlertBatchValidator.MaxAlerts + 1).Select(i => Alert($"fp{i}")).ToList());

        // Act
        var result = _sut.TestValidate(batch);

        // Assert
        result.ShouldHaveValidationErrorFor(b => b.Alerts)
            .WithErrorCode(AlertErrors.BatchTooLargeCode);
    }

    [Fact]
    public void GivenOneInvalidAlertInBatch_WhenValidate_ThenErrorPointsToThatAlert()
    {
        // Arrange
        var batch = new AlertBatch([Alert("a"), Alert("")]);

        // Act
        var result = _sut.TestValidate(batch);

        // Assert
        result.ShouldHaveValidationErrorFor("Alerts[1].Fingerprint")
            .WithErrorCode(AlertErrors.FingerprintRequiredCode);
    }

    #region Arrange

    private readonly AlertBatchValidator _sut = new();

    private static IncomingAlert Alert(string fingerprint) =>
        new(fingerprint, AlertStatus.Firing, new Dictionary<string, string>(), new Dictionary<string, string>(),
            DateTimeOffset.UnixEpoch, null);

    #endregion
}
```

**Implementation** — `src/Core/AlertIntake.Application/Alerts/` (new): `AlertStatus.cs`, `IncomingAlert.cs`, `AlertBatch.cs`, `AlertErrors.cs`, `IncomingAlertValidator.cs`, `AlertBatchValidator.cs`
```csharp
namespace AlertIntake.Application.Alerts;

public static class AlertErrors
{
    public const string FingerprintRequiredCode = "alerts.fingerprint_required";
    public const string FingerprintTooLongCode = "alerts.fingerprint_too_long";
    public const string StatusInvalidCode = "alerts.status_invalid";
    public const string LabelsOutOfLimitsCode = "alerts.labels_out_of_limits";
    public const string AnnotationsOutOfLimitsCode = "alerts.annotations_out_of_limits";
    public const string BatchEmptyCode = "alerts.batch_empty";
    public const string BatchTooLargeCode = "alerts.batch_too_large";
}

public enum AlertStatus { Firing, Resolved }

public sealed record IncomingAlert(
    string Fingerprint,
    AlertStatus Status,
    IReadOnlyDictionary<string, string> Labels,
    IReadOnlyDictionary<string, string> Annotations,
    DateTimeOffset StartsAt,
    string? GeneratorUrl);

public sealed record AlertBatch(IReadOnlyList<IncomingAlert> Alerts);

public sealed class IncomingAlertValidator : AbstractValidator<IncomingAlert>
{
    public const int MaxFingerprintLength = 64;
    public const int MaxLabels = 64;
    public const int MaxValueLength = 4096;

    public IncomingAlertValidator()
    {
        RuleFor(a => a.Fingerprint)
            .NotEmpty()
                .WithErrorCode(AlertErrors.FingerprintRequiredCode)
                .WithMessage("Fingerprint is required.")
            .MaximumLength(MaxFingerprintLength)
                .WithErrorCode(AlertErrors.FingerprintTooLongCode)
                .WithMessage($"Fingerprint may have at most {MaxFingerprintLength} characters.");

        RuleFor(a => a.Status)
            .IsInEnum()
            .WithErrorCode(AlertErrors.StatusInvalidCode)
            .WithMessage("Status must be 'firing' or 'resolved'.");

        RuleFor(a => a.Labels)
            .Must(BeWithinLimits)
            .WithErrorCode(AlertErrors.LabelsOutOfLimitsCode)
            .WithMessage("Too many labels or a value is too long.");

        RuleFor(a => a.Annotations)
            .Must(BeWithinLimits)
            .WithErrorCode(AlertErrors.AnnotationsOutOfLimitsCode)
            .WithMessage("Too many annotations or a value is too long.");
    }

    private static bool BeWithinLimits(IReadOnlyDictionary<string, string> values) =>
        values.Count <= MaxLabels && values.Values.All(v => v.Length <= MaxValueLength);
}

public sealed class AlertBatchValidator : AbstractValidator<AlertBatch>
{
    public const int MaxAlerts = 500;

    public AlertBatchValidator()
    {
        RuleFor(b => b.Alerts)
            .NotEmpty()
                .WithErrorCode(AlertErrors.BatchEmptyCode)
                .WithMessage("A batch must contain at least one alert.")
            .Must(a => a.Count <= MaxAlerts)
                .WithErrorCode(AlertErrors.BatchTooLargeCode)
                .WithMessage($"A batch may contain at most {MaxAlerts} alerts.");

        RuleForEach(b => b.Alerts).SetValidator(new IncomingAlertValidator());
    }
}
```

**Verify:** `dotnet test --filter "FullyQualifiedName~IncomingAlertValidatorTests|FullyQualifiedName~AlertBatchValidatorTests"` green.

### Step 2: Incident entity and in-memory repository
**Goal:** `Incident` entity that can only be created valid (private ctor + static `Create`, per `architecture.md`), and a logic-free, thread-safe singleton store.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Incidents/IncidentTests.cs` (new)
```csharp
public sealed class IncidentTests
{
    [Fact]
    public void GivenValidData_WhenCreate_ThenIncidentIsOpen()
    {
        // Act
        var incident = CreateIncident();

        // Assert
        incident.Status.ShouldBe(IncidentStatus.Open);
    }

    [Fact]
    public void GivenValidData_WhenCreate_ThenCopiesAlertFieldsAndCreatedAt()
    {
        // Act
        var incident = CreateIncident();

        // Assert
        incident.Fingerprint.ShouldBe(Fingerprint);
        incident.Labels.ShouldBe(Labels);
        incident.Annotations.ShouldBe(Annotations);
        incident.StartsAt.ShouldBe(StartsAt);
        incident.GeneratorUrl.ShouldBe(GeneratorUrl);
        incident.CreatedAt.ShouldBe(CreatedAt);
    }

    [Fact]
    public void GivenTwoCreations_WhenCreate_ThenEachIncidentHasUniqueNonEmptyId()
    {
        // Act
        var first = CreateIncident();
        var second = CreateIncident();

        // Assert
        first.Id.ShouldNotBe(Guid.Empty);
        first.Id.ShouldNotBe(second.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GivenBlankFingerprint_WhenCreate_ThenThrowsArgumentException(string fingerprint)
    {
        // Act
        var act = () => CreateIncident(fingerprint);

        // Assert
        act.ShouldThrow<ArgumentException>();
    }

    [Fact]
    public void GivenNullLabels_WhenCreate_ThenThrowsArgumentNullException()
    {
        // Act
        var act = () => Incident.Create(Fingerprint, null!, Annotations, StartsAt, GeneratorUrl, CreatedAt);

        // Assert
        act.ShouldThrow<ArgumentNullException>();
    }

    #region Arrange

    private const string Fingerprint = "abc123";
    private const string GeneratorUrl = "http://prometheus/graph";
    private static readonly DateTimeOffset StartsAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
    private static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string> { ["alertname"] = "High5xx" };
    private static readonly IReadOnlyDictionary<string, string> Annotations = new Dictionary<string, string> { ["summary"] = "5xx rate high" };

    private static Incident CreateIncident(string fingerprint = Fingerprint) =>
        Incident.Create(fingerprint, Labels, Annotations, StartsAt, GeneratorUrl, CreatedAt);

    #endregion
}
```

**Implementation** — `src/Core/AlertIntake.Application/Incidents/` (new): `IncidentStatus.cs`, `Incident.cs`
```csharp
namespace AlertIntake.Application.Incidents;

public enum IncidentStatus { Open }

public sealed class Incident
{
    public Guid Id { get; }
    public string Fingerprint { get; }
    public IncidentStatus Status { get; }
    public IReadOnlyDictionary<string, string> Labels { get; }
    public IReadOnlyDictionary<string, string> Annotations { get; }
    public DateTimeOffset StartsAt { get; }
    public string? GeneratorUrl { get; }
    public DateTimeOffset CreatedAt { get; }

    private Incident(Guid id, string fingerprint, IncidentStatus status,
        IReadOnlyDictionary<string, string> labels, IReadOnlyDictionary<string, string> annotations,
        DateTimeOffset startsAt, string? generatorUrl, DateTimeOffset createdAt)
    {
        Id = id;
        Fingerprint = fingerprint;
        Status = status;
        Labels = labels;
        Annotations = annotations;
        StartsAt = startsAt;
        GeneratorUrl = generatorUrl;
        CreatedAt = createdAt;
    }

    public static Incident Create(string fingerprint,
        IReadOnlyDictionary<string, string> labels, IReadOnlyDictionary<string, string> annotations,
        DateTimeOffset startsAt, string? generatorUrl, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fingerprint);
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(annotations);

        return new Incident(Guid.NewGuid(), fingerprint, IncidentStatus.Open,
            labels, annotations, startsAt, generatorUrl, createdAt);
    }
}
```

**Repository (no unit tests)**, per `architecture.md` / `testing.md`: it only delegates to `ConcurrentDictionary`, whose `TryAdd` makes "add if no open incident with this fingerprint" atomic. The dedup rule is tested in the service (Step 3) and end to end (Step 4).

`src/Core/AlertIntake.Application/Incidents/IIncidentRepository.cs`, `InMemoryIncidentRepository.cs` (new)
```csharp
public interface IIncidentRepository
{
    /// <summary>Stores the incident unless an open incident with the same fingerprint exists. Atomic.</summary>
    bool TryAddOpen(Incident incident);
    Incident? FindOpenByFingerprint(string fingerprint);
    IReadOnlyCollection<Incident> GetAll();
}

[ExcludeFromCodeCoverage]
public sealed class InMemoryIncidentRepository : IIncidentRepository
{
    private readonly ConcurrentDictionary<string, Incident> _openByFingerprint = new(StringComparer.Ordinal);

    public bool TryAddOpen(Incident incident) => _openByFingerprint.TryAdd(incident.Fingerprint, incident);

    public Incident? FindOpenByFingerprint(string fingerprint) => _openByFingerprint.GetValueOrDefault(fingerprint);

    public IReadOnlyCollection<Incident> GetAll() => _openByFingerprint.Values.ToArray();
}
```

**Verify:** `dotnet test --filter "FullyQualifiedName~IncidentTests"` green.

### Step 3: Alert intake service
**Goal:** Business rules: validate the whole batch first (invalid → `ErrorDto` with code, nothing stored; no exceptions), ignore resolved alerts, create one incident per firing alert, count duplicates.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Common/ValidationResultExtensionsTests.cs` (new)
```csharp
public sealed class ValidationResultExtensionsTests
{
    [Fact]
    public void GivenValidationFailures_WhenToErrorDto_ThenSetsCodeAndMessage()
    {
        // Arrange
        var validation = new ValidationResult([new ValidationFailure("Alerts[0].Fingerprint", "Fingerprint is required.")]);

        // Act
        var error = validation.ToErrorDto(Code, Message);

        // Assert
        error.Code.ShouldBe(Code);
        error.Message.ShouldBe(Message);
    }

    [Fact]
    public void GivenFailuresForSameProperty_WhenToErrorDto_ThenGroupsMessagesByProperty()
    {
        // Arrange
        var validation = new ValidationResult(
        [
            new ValidationFailure("Alerts[0].Fingerprint", "Fingerprint is required."),
            new ValidationFailure("Alerts[0].Fingerprint", "Fingerprint is too long."),
            new ValidationFailure("Alerts", "A batch may contain at most 500 alerts."),
        ]);

        // Act
        var error = validation.ToErrorDto(Code, Message);

        // Assert
        error.Details.Count.ShouldBe(2);
        error.Details["Alerts[0].Fingerprint"].ShouldBe(["Fingerprint is required.", "Fingerprint is too long."]);
        error.Details["Alerts"].ShouldBe(["A batch may contain at most 500 alerts."]);
    }

    #region Arrange

    private const string Code = "test.code";
    private const string Message = "Test message.";

    #endregion
}
```

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Alerts/AlertIntakeServiceTests.cs` (new)
```csharp
public sealed class AlertIntakeServiceTests
{
    [Fact]
    public void GivenFiringAlerts_WhenIntake_ThenCreatesIncidentPerAlert()
    {
        // Arrange
        var batch = new AlertBatch([Alert("a"), Alert("b")]);

        // Act
        var result = _sut.Intake(batch);

        // Assert
        result.AsT0.Created.ShouldBe(2);
        _repository.Received(2).TryAddOpen(Arg.Any<Incident>());
    }

    [Fact]
    public void GivenResolvedAlert_WhenIntake_ThenIgnoresIt()
    {
        // Arrange
        var batch = new AlertBatch([Alert("a", AlertStatus.Resolved)]);

        // Act
        var result = _sut.Intake(batch);

        // Assert
        result.AsT0.Ignored.ShouldBe(1);
        _repository.DidNotReceive().TryAddOpen(Arg.Any<Incident>());
    }

    [Fact]
    public void GivenOpenIncidentExists_WhenIntakeSameFingerprint_ThenCountsDuplicate()
    {
        // Arrange
        _repository.TryAddOpen(Arg.Any<Incident>()).Returns(false);
        var batch = new AlertBatch([Alert("a")]);

        // Act
        var result = _sut.Intake(batch);

        // Assert
        result.AsT0.Created.ShouldBe(0);
        result.AsT0.Duplicates.ShouldBe(1);
    }

    [Fact]
    public void GivenFiringAlert_WhenIntake_ThenIncidentIsOpenWithAlertFieldsAndClockTime()
    {
        // Arrange
        var batch = new AlertBatch([Alert("a")]);

        // Act
        _sut.Intake(batch);

        // Assert
        _repository.Received(1).TryAddOpen(Arg.Is<Incident>(i =>
            i.Fingerprint == "a" &&
            i.Status == IncidentStatus.Open &&
            i.CreatedAt == Now));
    }

    [Fact]
    public void GivenInvalidBatch_WhenIntake_ThenReturnsInvalidBatchErrorAndStoresNothing()
    {
        // Arrange
        _validator.Validate(Arg.Any<AlertBatch>())
            .Returns(new ValidationResult([new ValidationFailure("Alerts[0].Fingerprint", "required")]));
        var batch = new AlertBatch([Alert("")]);

        // Act
        var result = _sut.Intake(batch);

        // Assert
        result.IsT1.ShouldBeTrue();
        result.AsT1.Code.ShouldBe(AlertErrors.InvalidBatchCode);
        result.AsT1.Details.ShouldContainKey("Alerts[0].Fingerprint");
        _repository.DidNotReceive().TryAddOpen(Arg.Any<Incident>());
    }

    #region Arrange

    private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private readonly IIncidentRepository _repository = Substitute.For<IIncidentRepository>();
    private readonly IValidator<AlertBatch> _validator = Substitute.For<IValidator<AlertBatch>>();
    private readonly TimeProvider _clock = Substitute.For<TimeProvider>();
    private readonly AlertIntakeService _sut;

    public AlertIntakeServiceTests()
    {
        _clock.GetUtcNow().Returns(Now);
        _validator.Validate(Arg.Any<AlertBatch>()).Returns(new ValidationResult());
        _repository.TryAddOpen(Arg.Any<Incident>()).Returns(true);
        _sut = new AlertIntakeService(_repository, _validator, _clock);
    }

    private static IncomingAlert Alert(string fingerprint, AlertStatus status = AlertStatus.Firing) =>
        new(fingerprint, status, new Dictionary<string, string>(), new Dictionary<string, string>(),
            DateTimeOffset.UnixEpoch, null);

    #endregion
}
```

**Implementation** — `src/Core/AlertIntake.Application/Common/ErrorDto.cs`, `Common/ValidationResultExtensions.cs` (new), `Alerts/AlertErrors.cs` (modified), `Alerts/IntakeResult.cs`, `Alerts/IAlertIntakeService.cs`, `Alerts/AlertIntakeService.cs` (new); `AlertIntake.Application.csproj` (modified: add `OneOf` 3.x)
```csharp
namespace AlertIntake.Application.Common;

/// <summary>Expected failure returned instead of thrown (see architecture.md).</summary>
public sealed record ErrorDto(string Code, string Message, IReadOnlyDictionary<string, string[]> Details);

public static class ValidationResultExtensions
{
    public static ErrorDto ToErrorDto(this ValidationResult validation, string code, string message) =>
        new(code, message,
            validation.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
}
```
```csharp
namespace AlertIntake.Application.Alerts;

public static class AlertErrors // constant added to the class from Step 1
{
    public const string InvalidBatchCode = "alerts.invalid_batch";
}

public sealed record IntakeResult(int Created, int Duplicates, int Ignored);

public interface IAlertIntakeService
{
    OneOf<IntakeResult, ErrorDto> Intake(AlertBatch batch);
}

public sealed class AlertIntakeService(
    IIncidentRepository repository,
    IValidator<AlertBatch> validator,
    TimeProvider clock) : IAlertIntakeService
{
    public OneOf<IntakeResult, ErrorDto> Intake(AlertBatch batch)
    {
        var validation = validator.Validate(batch);
        if (!validation.IsValid)
        {
            return validation.ToErrorDto(AlertErrors.InvalidBatchCode, "Alert batch is invalid.");
        }

        int created = 0, duplicates = 0, ignored = 0;
        var now = clock.GetUtcNow();

        foreach (var alert in batch.Alerts)
        {
            if (alert.Status == AlertStatus.Resolved)
            {
                ignored++;
                continue;
            }

            var incident = Incident.Create(alert.Fingerprint, alert.Labels, alert.Annotations,
                alert.StartsAt, alert.GeneratorUrl, now);

            if (repository.TryAddOpen(incident))
            {
                created++;
            }
            else
            {
                duplicates++;
            }
        }

        return new IntakeResult(created, duplicates, ignored);
    }
}
```
Note: the in-memory repository is synchronous, so the service stays synchronous; switch to `Task` when durable storage arrives.

**Verify:** `dotnet test --filter "FullyQualifiedName~ValidationResultExtensionsTests|FullyQualifiedName~AlertIntakeServiceTests"` green.

### Step 4: DI registration and Alertmanager webhook endpoint
**Goal:** `POST /alerts/alertmanager` — `400` for malformed payloads, `202` after persisting; template endpoint removed. DI registration has no unit tests (`testing.md`); it is exercised by the integration tests below.

**Integration tests first** — `tests/AlertIntake.Api.IntegrationTests/AlertmanagerEndpointTests.cs` (new project: xUnit, Shouldly, `Microsoft.AspNetCore.Mvc.Testing` 10.0.x matching `Microsoft.AspNetCore.OpenApi` 10.0.2, reference to `AlertIntake.Api`; add with `dotnet sln AlertIntake.slnx add tests/AlertIntake.Api.IntegrationTests/AlertIntake.Api.IntegrationTests.csproj`)
```csharp
public sealed class AlertmanagerEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task GivenFiringAlerts_WhenPostAlerts_Then202AndIncidentsStored()
    {
        // Arrange
        var payload = Payloads.Firing("fp-202-a", "fp-202-b");

        // Act
        var response = await _client.PostAsJsonAsync(Route, payload);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        Repository.FindOpenByFingerprint("fp-202-a").ShouldNotBeNull();
        Repository.FindOpenByFingerprint("fp-202-b").ShouldNotBeNull();
    }

    [Fact]
    public async Task GivenSameAlertSentTwice_WhenPostAlerts_ThenOneIncident()
    {
        // Arrange
        var payload = Payloads.Firing("fp-dup");
        await _client.PostAsJsonAsync(Route, payload);

        // Act
        var response = await _client.PostAsJsonAsync(Route, payload);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        Repository.GetAll().Count(i => i.Fingerprint == "fp-dup").ShouldBe(1);
    }

    [Fact]
    public async Task GivenResolvedAlert_WhenPostAlerts_Then202AndNothingStored()
    {
        // Arrange
        var payload = Payloads.Resolved("fp-resolved");

        // Act
        var response = await _client.PostAsJsonAsync(Route, payload);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        Repository.FindOpenByFingerprint("fp-resolved").ShouldBeNull();
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("""{"version":"4","status":"firing","alerts":[]}""")]
    [InlineData("""{"version":"4","status":"firing","alerts":[{"status":"weird","fingerprint":"x","labels":{},"annotations":{},"startsAt":"2026-12-01T10:00:00Z"}]}""")]
    [InlineData("""{"version":"4","status":"firing","alerts":[{"status":"firing","fingerprint":"","labels":{},"annotations":{},"startsAt":"2026-12-01T10:00:00Z"}]}""")]
    public async Task GivenMalformedPayload_WhenPostAlerts_Then400AndNothingStored(string body)
    {
        // Arrange
        var countBefore = Repository.GetAll().Count;
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PostAsync(Route, content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        Repository.GetAll().Count.ShouldBe(countBefore);
    }

    [Fact]
    public async Task GivenAlertWithEmptyFingerprint_WhenPostAlerts_Then400WithErrorCode()
    {
        // Arrange
        var payload = Payloads.Firing("");

        // Act
        var response = await _client.PostAsJsonAsync(Route, payload);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("code").GetString().ShouldBe(AlertErrors.InvalidBatchCode);
    }

    #region Arrange

    private const string Route = "/alerts/alertmanager";
    private readonly HttpClient _client = factory.CreateClient();
    private IIncidentRepository Repository => factory.Services.GetRequiredService<IIncidentRepository>();

    #endregion
}
```
`Payloads` (new, test project) builds Alertmanager v4 webhook bodies. Fingerprints are unique per test because the singleton repository is shared by the class fixture.

**Implementation**
- `src/Core/AlertIntake.Application/DependencyInjection.cs` (new; `AlertIntake.Application.csproj` modified: add `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.x)
  ```csharp
  namespace AlertIntake.Application;

  public static class DependencyInjection
  {
      public static IServiceCollection AddApplication(this IServiceCollection services)
      {
          services.TryAddSingleton(TimeProvider.System);
          services.AddValidatorsFromAssemblyContaining<AlertBatchValidator>(ServiceLifetime.Singleton);
          services.AddSingleton<IIncidentRepository, InMemoryIncidentRepository>();
          services.AddSingleton<IAlertIntakeService, AlertIntakeService>();
          return services;
      }
  }
  ```
- `src/Api/AlertIntake.Api/Alertmanager/AlertmanagerWebhook.cs` (new) — DTOs for webhook v4 (`version`, `groupKey`, `status`, `receiver`, `alerts[]` with `status`, `fingerprint`, `labels`, `annotations`, `startsAt`, `generatorURL`); alert `status` uses `JsonStringEnumConverter<AlertStatus>` (unknown string → binding failure → `400`); `ToAlertBatch()` mapping.
- `src/Api/AlertIntake.Api/Common/ErrorDtoExtensions.cs` (new) — maps `ErrorDto` to the HTTP response; covered by the integration test `GivenAlertWithEmptyFingerprint_WhenPostAlerts_Then400WithErrorCode`.
  ```csharp
  namespace AlertIntake.Api.Common;

  public static class ErrorDtoExtensions
  {
      public static IResult ToValidationProblem(this ErrorDto error) =>
          Results.ValidationProblem(
              error.Details,
              error.Message,
              extensions: new Dictionary<string, object?> { ["code"] = error.Code });
  }
  ```
- `src/Api/AlertIntake.Api/Program.cs` (modified) — remove `/weatherforecast` and `WeatherForecast`; call `AddApplication()`; map the endpoint; add `public partial class Program;`.
  ```csharp
  app.MapPost("/alerts/alertmanager", (AlertmanagerWebhook webhook, IAlertIntakeService intake, ILogger<Program> logger) =>
      {
          var outcome = intake.Intake(webhook.ToAlertBatch());

          if (outcome.TryPickT1(out var error, out var result))
          {
              return error.ToValidationProblem();
          }

          // counts only, never alert content
          logger.LogInformation(
              "Alert intake: {Created} created, {Duplicates} duplicates, {Ignored} ignored",
              result.Created, result.Duplicates, result.Ignored);

          return Results.Accepted();
      })
      .WithMetadata(new RequestSizeLimitAttribute(1_048_576));
  ```

**Verify:** `dotnet test --filter "FullyQualifiedName~AlertmanagerEndpointTests"` green, then `dotnet build AlertIntake.slnx` and `dotnet test AlertIntake.slnx` green.

### Step 5: Update README.md
**Goal:** Keep design docs in sync.

- **Endpoint:** remove "with Bearer authentication" (auth postponed to a later feature; note the endpoint must stay on a trusted network); document dedup rule (fingerprint while an open incident exists), one incident per alert, resolved alerts accepted and ignored, `400` for malformed payloads, 1 MB body limit.
- **Validation:** FluentValidation validators in Application.
- **Project layout:** add `tests/AlertIntake.Api.IntegrationTests`.

**Verify:** README sections match the implemented behavior (manual review).

## Success criteria coverage

| Success criterion | Covered by (step / test) |
|-------------------|--------------------------|
| Incident is always created valid and open (entity invariants) | Step 2 / `IncidentTests` |
| Webhook with firing alerts → `202` after persisting | Step 4 / `GivenFiringAlerts_WhenPostAlerts_Then202AndIncidentsStored` |
| Each firing alert in a group creates its own incident | Step 3 / `GivenFiringAlerts_WhenIntake_ThenCreatesIncidentPerAlert`; Step 4 / `GivenFiringAlerts_WhenPostAlerts_Then202AndIncidentsStored` |
| Firing alert with open incident of same fingerprint creates nothing | Step 3 / `GivenOpenIncidentExists_WhenIntakeSameFingerprint_ThenCountsDuplicate`; Step 4 / `GivenSameAlertSentTwice_WhenPostAlerts_ThenOneIncident`; atomicity from `ConcurrentDictionary.TryAdd` (Step 2) |
| Resolved alerts accepted, nothing created or changed | Step 3 / `GivenResolvedAlert_WhenIntake_ThenIgnoresIt`; Step 4 / `GivenResolvedAlert_WhenPostAlerts_Then202AndNothingStored` |
| Malformed payload rejected, nothing stored | Step 1 / `IncomingAlertValidatorTests`, `AlertBatchValidatorTests`; Step 3 / `ValidationResultExtensionsTests`, `GivenInvalidBatch_WhenIntake_ThenReturnsInvalidBatchErrorAndStoresNothing`; Step 4 / `GivenMalformedPayload_WhenPostAlerts_Then400AndNothingStored`, `GivenAlertWithEmptyFingerprint_WhenPostAlerts_Then400WithErrorCode` |

## Risks and mitigations
- No authentication → endpoint must not be exposed beyond a trusted network until the auth feature lands; README states it.
- Race between concurrent webhooks with the same fingerprint → `ConcurrentDictionary.TryAdd` is atomic; no check-then-add in the service.
- Untrusted alert content (size, log injection) → 1 MB body limit, per-alert and per-batch validator limits, logs carry counts only.
- Package version mismatch for `Microsoft.AspNetCore.Mvc.Testing` → pin to the same 10.0.x line as `Microsoft.AspNetCore.OpenApi` (10.0.2).
- Shared singleton repository across integration tests → unique fingerprints per test.
- Incidents lost on restart → accepted for MVP (README); repository interface keeps durable storage swappable.

## Open questions
- Limits (1 MB body, 500 alerts per batch, 64 labels/annotations, 4096 chars per value, 64-char fingerprint) are proposed defaults; confirm.
- What closes an incident (so a fingerprint can open a new one) — out of scope; `IncidentStatus` has only `Open` until the worker/workflow feature defines it.
- Should `UseHttpsRedirection` stay for the webhook in non-Development environments (Alertmanager may call over plain HTTP inside the cluster)?
- Shared `Directory.Build.props` / `Directory.Packages.props` — left as a separate chore.
