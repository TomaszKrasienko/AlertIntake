# Log evidence: implementation plan

> **On hold: do not implement yet.** Log retrieval was split out and built first: `.claude/documents/archive/log-retrieval/PLAN.md` (done).
> - Steps 2, 3, 4 and 6 (query, redaction, limits, Seq) moved there and were removed here; step numbers are unchanged.
> - Steps 1 and 5 are outdated: `LogEvidence` should not be a domain entity holding DTOs, and the collector must use `ILogRetrievalService`.
> - The snippets predate the conventions "no null checks on non-nullable parameters" and "test exceptions with Record". When `Incident` is changed, also remove the existing guards in `Incident.Create` and update `IncidentTests`.
> - Re-plan with `/feature-plan log-evidence` after `log-retrieval` is done.

## Overview
- **Goal:** when a new incident is saved, automatically start the analysis workflow, whose first step deterministically collects the affected service's logs around the alert start (bounded, redacted) and saves them on the incident as evidence for the later diagnosis agent.
- **Readiness today:** Partial. Intake, `Incident` and the in-memory repository exist. The workflow project is an empty shell. Evidence, the `NeedsHuman` status, incident updates, the background worker and Seq are missing.
- **Approach:**
  - Evidence logic lives in Application: query building from whitelisted labels, redaction, size limits, and the collector service behind `ILogSource`.
  - Seq is implemented in a new `AlertIntake.Infrastructure` project. Another provider only needs a new `ILogSource` implementation.
  - The MAF `EvidenceExecutor` in `AlertIntake.AnalysisWorkflow` stays thin and delegates to the collector.
  - Saving a new incident puts its id on an in-memory queue; `AnalysisWorker` (background service) reads it and starts the workflow. The alert sender does not wait for it.

## Architecture

```mermaid
flowchart LR
    AM[Alertmanager] -- webhook --> EP
    subgraph Api [AlertIntake.Api]
        EP["POST /alerts/alertmanager"]
    end
    subgraph App [AlertIntake.Application]
        IN[AlertIntakeService]
        REPO[(IIncidentRepository)]
        QU[[IIncidentQueue]]
        C[EvidenceCollector]
        H["LogQueryFactory, LogRedactor, LogTrimmer"]
        LS[[ILogSource]]
    end
    subgraph Wf [AlertIntake.AnalysisWorkflow]
        WK[AnalysisWorker] --> R[AnalysisWorkflowRunner] --> EX["EvidenceExecutor (step 1)"]
    end
    subgraph Infra [AlertIntake.Infrastructure]
        SEQ[SeqLogSource]
    end
    EP --> IN
    IN -- "1. save" --> REPO
    IN -- "2. enqueue id" --> QU
    QU -- "3. new incident" --> WK
    EX --> C
    C --> H
    C --> LS
    C -- "save evidence" --> REPO
    SEQ -. implements .-> LS
    SEQ -- "GET /api/events" --> S[(Seq)]
```

Project references: Api → Application, Infrastructure, AnalysisWorkflow; AnalysisWorkflow → Application; Infrastructure → Application. Application references none of them.

## Steps

### Step 1: Evidence on the incident (domain + repository)
**Goal:** an incident can carry log evidence and can be marked as needing a human, with a thread-safe replace in the repository.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Evidence/LogEvidenceTests.cs` (new)
```csharp
public sealed class LogEvidenceTests
{
    [Fact]
    public void GivenEntries_WhenCollected_ThenStatusCollectedWithEntries()
    {
        // Act
        var evidence = LogEvidence.Collected([Entry("boom")], truncated: true, _now);

        // Assert
        evidence.Status.ShouldBe(EvidenceStatus.Collected);
        evidence.Entries.Count.ShouldBe(1);
        evidence.Truncated.ShouldBeTrue();
        evidence.Reason.ShouldBeNull();
        evidence.CollectedAt.ShouldBe(_now);
    }

    [Fact]
    public void GivenNoEntries_WhenCollected_ThenThrows()
    {
        // Act
        var act = () => LogEvidence.Collected([], truncated: false, _now);

        // Assert
        act.ShouldThrow<ArgumentException>();
    }

    [Fact]
    public void GivenNothingFound_WhenNoLogsFound_ThenStatusNoLogsFoundWithoutEntries()
    {
        // Act
        var evidence = LogEvidence.NoLogsFound(_now);

        // Assert
        evidence.Status.ShouldBe(EvidenceStatus.NoLogsFound);
        evidence.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void GivenReason_WhenNotCollectable_ThenStatusNotCollectableWithReason()
    {
        // Act
        var evidence = LogEvidence.NotCollectable("Label 'service' is missing.", _now);

        // Assert
        evidence.Status.ShouldBe(EvidenceStatus.NotCollectable);
        evidence.Reason.ShouldBe("Label 'service' is missing.");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void GivenBlankReason_WhenNotCollectable_ThenThrows(string reason)
    {
        // Act
        var act = () => LogEvidence.NotCollectable(reason, _now);

        // Assert
        act.ShouldThrow<ArgumentException>();
    }

    #region Arrange
    private readonly DateTimeOffset _now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);

    private LogEntryDto Entry(string message) => new(_now, "Error", message);
    #endregion
}
```

`tests/AlertIntake.Application.UnitTests/Incidents/IncidentTests.cs` (modified), new tests:
```csharp
[Fact]
public void GivenOpenIncident_WhenWithEvidence_ThenNewInstanceWithEvidenceAndSameIdentity()
{
    // Arrange
    var incident = CreateIncident();
    var evidence = LogEvidence.NoLogsFound(_now);

    // Act
    var updated = incident.WithEvidence(evidence);

    // Assert
    updated.ShouldNotBeSameAs(incident);
    updated.Id.ShouldBe(incident.Id);
    updated.Fingerprint.ShouldBe(incident.Fingerprint);
    updated.Status.ShouldBe(IncidentStatus.Open);
    updated.Evidence.ShouldBe(evidence);
    incident.Evidence.ShouldBeNull();
}

[Fact]
public void GivenOpenIncident_WhenMarkNeedsHuman_ThenStatusNeedsHumanWithReason()
{
    // Arrange
    var incident = CreateIncident();

    // Act
    var updated = incident.MarkNeedsHuman("Log source unavailable.");

    // Assert
    updated.Status.ShouldBe(IncidentStatus.NeedsHuman);
    updated.NeedsHumanReason.ShouldBe("Log source unavailable.");
    updated.Id.ShouldBe(incident.Id);
}

[Fact]
public void GivenBlankReason_WhenMarkNeedsHuman_ThenThrows()
{
    // Arrange
    var incident = CreateIncident();

    // Act
    var act = () => incident.MarkNeedsHuman(" ");

    // Assert
    act.ShouldThrow<ArgumentException>();
}
```

**Implementation**
- `src/Core/AlertIntake.Application/Evidence/Enums/EvidenceStatus.cs` (new): `Collected`, `NoLogsFound`, `NotCollectable`.
- `src/Core/AlertIntake.Application/Evidence/DTOs/LogEntryDto.cs` (new):
  ```csharp
  public sealed record LogEntryDto(DateTimeOffset Timestamp, string Level, string Message);
  ```
- `src/Core/AlertIntake.Application/Evidence/LogEvidence.cs` (new):
  ```csharp
  public sealed class LogEvidence
  {
      public EvidenceStatus Status { get; }
      public IReadOnlyList<LogEntryDto> Entries { get; }
      public bool Truncated { get; }
      public string? Reason { get; }
      public DateTimeOffset CollectedAt { get; }

      private LogEvidence(EvidenceStatus status, IReadOnlyList<LogEntryDto> entries, bool truncated, string? reason, DateTimeOffset collectedAt) { ... }

      public static LogEvidence Collected(IReadOnlyList<LogEntryDto> entries, bool truncated, DateTimeOffset collectedAt)
      {
          ArgumentNullException.ThrowIfNull(entries);
          if (entries.Count == 0)
          {
              throw new ArgumentException("Collected evidence needs at least one entry.", nameof(entries));
          }

          return new LogEvidence(EvidenceStatus.Collected, entries, truncated, reason: null, collectedAt);
      }

      public static LogEvidence NoLogsFound(DateTimeOffset collectedAt) => new(EvidenceStatus.NoLogsFound, [], truncated: false, reason: null, collectedAt);

      public static LogEvidence NotCollectable(string reason, DateTimeOffset collectedAt)
      {
          ArgumentException.ThrowIfNullOrWhiteSpace(reason);
          return new LogEvidence(EvidenceStatus.NotCollectable, [], truncated: false, reason, collectedAt);
      }
  }
  ```
- `src/Core/AlertIntake.Application/Incidents/IncidentStatus.cs` (modified): add `NeedsHuman`.
- `src/Core/AlertIntake.Application/Incidents/Incident.cs` (modified): add `LogEvidence? Evidence` and `string? NeedsHumanReason` (private ctor gets both). `Create` sets them to `null`.
  ```csharp
  public Incident WithEvidence(LogEvidence evidence)
  {
      ArgumentNullException.ThrowIfNull(evidence);
      return new Incident(Id, Fingerprint, Status, Labels, Annotations, StartsAt, GeneratorUrl, CreatedAt, evidence, NeedsHumanReason);
  }

  public Incident MarkNeedsHuman(string reason)
  {
      ArgumentException.ThrowIfNullOrWhiteSpace(reason);
      return new Incident(Id, Fingerprint, IncidentStatus.NeedsHuman, Labels, Annotations, StartsAt, GeneratorUrl, CreatedAt, Evidence, reason);
  }
  ```
- `src/Core/AlertIntake.Application/Incidents/IIncidentRepository.cs` (modified):
  ```csharp
  Incident? GetById(Guid id);

  /// <summary>Atomically replaces <paramref name="current"/> with <paramref name="updated"/>; false if the stored incident changed in the meantime.</summary>
  bool TryReplace(Incident current, Incident updated);
  ```
- `src/Core/AlertIntake.Application/Incidents/InMemoryIncidentRepository.cs` (modified, still `[ExcludeFromCodeCoverage]`, no logic):
  ```csharp
  public Incident? GetById(Guid id) => _openByFingerprint.Values.FirstOrDefault(incident => incident.Id == id);

  public bool TryReplace(Incident current, Incident updated) => _openByFingerprint.TryUpdate(current.Fingerprint, updated, current);
  ```
  `TryUpdate` compares by reference (`Incident` does not override `Equals`), which makes the compare-and-swap atomic.

**Verify:** `dotnet test tests/AlertIntake.Application.UnitTests --filter "FullyQualifiedName~LogEvidenceTests|FullyQualifiedName~IncidentTests"` green; `dotnet build AlertIntake.slnx` green.

### Step 5: Evidence collector service
**Goal:** orchestrate one incident: load → build query → `ILogSource` → redact → trim → save evidence; provider error → `NeedsHuman`.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Evidence/EvidenceCollectorTests.cs` (new). Uses real `LogQueryFactory`, `LogRedactor` and `LogTrimmer` (pure, deterministic); substitutes `ILogSource`, `IIncidentRepository` and `TimeProvider`.
```csharp
public sealed class EvidenceCollectorTests
{
    [Fact]
    public async Task GivenLogsFound_WhenCollect_ThenSavesRedactedCollectedEvidence()
    {
        // Arrange
        _logSource.QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>())
            .Returns(new LogBatchDto([new LogEntryDto(_now, "Error", "password=hunter2 failed")]));

        // Act
        var result = await _sut.CollectAsync(_incident.Id, CancellationToken.None);

        // Assert
        var evidence = result.AsT0;
        evidence.Status.ShouldBe(EvidenceStatus.Collected);
        evidence.Entries[0].Message.ShouldBe("password=[REDACTED:secret] failed");
        _repository.Received(1).TryReplace(_incident, Arg.Is<Incident>(i => i.Evidence == evidence && i.Status == IncidentStatus.Open));
    }

    [Fact]
    public async Task GivenNoLogs_WhenCollect_ThenSavesNoLogsFoundEvidence()
    {
        // Arrange
        _logSource.QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>()).Returns(new LogBatchDto([]));

        // Act
        var result = await _sut.CollectAsync(_incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(EvidenceStatus.NoLogsFound);
    }

    [Fact]
    public async Task GivenIncidentWithoutServiceLabel_WhenCollect_ThenSavesNotCollectableAndDoesNotQuery()
    {
        // Arrange
        var incident = StoreIncident(new Dictionary<string, string>(StringComparer.Ordinal) { ["alertname"] = "High5xx" });

        // Act
        var result = await _sut.CollectAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(EvidenceStatus.NotCollectable);
        result.AsT0.Reason.ShouldBe("Label 'service' is missing.");
        await _logSource.DidNotReceive().QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenLogSourceError_WhenCollect_ThenMarksNeedsHumanAndReturnsError()
    {
        // Arrange
        var unavailable = new ErrorDto(EvidenceErrors.LogSourceUnavailableCode, "Seq returned 503.", new Dictionary<string, string[]>(StringComparer.Ordinal));
        _logSource.QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>()).Returns(unavailable);

        // Act
        var result = await _sut.CollectAsync(_incident.Id, CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(EvidenceErrors.LogSourceUnavailableCode);
        _repository.Received(1).TryReplace(_incident, Arg.Is<Incident>(i => i.Status == IncidentStatus.NeedsHuman && i.NeedsHumanReason == "Seq returned 503."));
        await _logSource.Received(1).QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenUnknownIncident_WhenCollect_ThenNotFoundError()
    {
        // Act
        var result = await _sut.CollectAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(IncidentErrors.NotFoundCode);
    }

    [Fact]
    public async Task GivenIncidentChangedConcurrently_WhenCollect_ThenConcurrentUpdateError()
    {
        // Arrange
        _logSource.QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>()).Returns(new LogBatchDto([]));
        _repository.TryReplace(Arg.Any<Incident>(), Arg.Any<Incident>()).Returns(false);

        // Act
        var result = await _sut.CollectAsync(_incident.Id, CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(IncidentErrors.ConcurrentUpdateCode);
    }

    [Fact]
    public async Task GivenIncident_WhenCollect_ThenQueriesWithWindowAroundStartsAt()
    {
        // Arrange
        _logSource.QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>()).Returns(new LogBatchDto([]));

        // Act
        await _sut.CollectAsync(_incident.Id, CancellationToken.None);

        // Assert
        await _logSource.Received(1).QueryAsync(
            Arg.Is<LogQueryDto>(q => q.Service == "orders" && q.From == _startsAt.AddMinutes(-15) && q.To == _startsAt.AddMinutes(5)),
            Arg.Any<CancellationToken>());
    }

    #region Arrange
    private readonly DateTimeOffset _now = new(2026, 12, 7, 10, 30, 0, TimeSpan.Zero);
    private readonly DateTimeOffset _startsAt = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);
    private readonly ILogSource _logSource = Substitute.For<ILogSource>();
    private readonly IIncidentRepository _repository = Substitute.For<IIncidentRepository>();
    private readonly TimeProvider _clock = Substitute.For<TimeProvider>();
    private readonly Incident _incident;
    private readonly EvidenceCollector _sut;

    public EvidenceCollectorTests()
    {
        _clock.GetUtcNow().Returns(_now);
        _repository.TryReplace(Arg.Any<Incident>(), Arg.Any<Incident>()).Returns(true);
        _incident = StoreIncident(new Dictionary<string, string>(StringComparer.Ordinal) { ["service"] = "orders" });
        var options = Options.Create(new EvidenceOptions());
        _sut = new EvidenceCollector(_repository, new LogQueryFactory(options), _logSource, new LogRedactor(), new LogTrimmer(options), _clock);
    }

    private Incident StoreIncident(Dictionary<string, string> labels)
    {
        var incident = Incident.Create(Guid.NewGuid().ToString("N"), labels, new Dictionary<string, string>(StringComparer.Ordinal), _startsAt, null, _startsAt);
        _repository.GetById(incident.Id).Returns(incident);
        return incident;
    }
    #endregion
}
```

**Implementation**
- `src/Core/AlertIntake.Application/Evidence/DTOs/LogBatchDto.cs` (new): `record LogBatchDto(IReadOnlyList<LogEntryDto> Entries)`. Needed because `OneOf` has no implicit conversion from interface types.
- `src/Core/AlertIntake.Application/Evidence/Services/ILogSource.cs` (new): the provider abstraction.
  ```csharp
  /// <summary>Read-only log provider (Seq, Loki, ...). Returns provider failures as ErrorDto with EvidenceErrors.LogSourceUnavailableCode.</summary>
  public interface ILogSource
  {
      Task<OneOf<LogBatchDto, ErrorDto>> QueryAsync(LogQueryDto query, CancellationToken cancellationToken);
  }
  ```
- `src/Core/AlertIntake.Application/Evidence/Services/IEvidenceCollector.cs` + `Services/Implementations/EvidenceCollector.cs` (new):
  ```csharp
  public async Task<OneOf<LogEvidence, ErrorDto>> CollectAsync(Guid incidentId, CancellationToken cancellationToken)
  {
      var incident = repository.GetById(incidentId);
      if (incident is null)
      {
          return Error(IncidentErrors.NotFoundCode, "Incident not found.");
      }

      var now = clock.GetUtcNow();
      if (queryFactory.Create(incident).TryPickT1(out var notCollectable, out var query))
      {
          return Save(incident, LogEvidence.NotCollectable(notCollectable.Message, now));
      }

      var outcome = await logSource.QueryAsync(query, cancellationToken).ConfigureAwait(false);
      if (outcome.TryPickT1(out var sourceError, out var batch))
      {
          var replaced = repository.TryReplace(incident, incident.MarkNeedsHuman(sourceError.Message));
          return replaced ? sourceError : Error(IncidentErrors.ConcurrentUpdateCode, "Incident changed during evidence collection.");
      }

      if (batch.Entries.Count == 0)
      {
          return Save(incident, LogEvidence.NoLogsFound(now));
      }

      var trimmed = trimmer.Trim(redactor.Redact(batch.Entries));
      return Save(incident, LogEvidence.Collected(trimmed.Entries, trimmed.Truncated, now));
  }
  ```
  Redaction runs before trimming, so the byte limit applies to what is stored.
- `src/Core/AlertIntake.Application/DependencyInjection.cs` (modified): register `ILogQueryFactory`, `ILogRedactor`, `ILogTrimmer` and `IEvidenceCollector` as singletons; `services.AddOptions<EvidenceOptions>().BindConfiguration("Evidence")` is done by the host (Api) so Application does not need the configuration binder. `AddApplication` only calls `services.AddOptions<EvidenceOptions>()`.

**Verify:** `dotnet test tests/AlertIntake.Application.UnitTests` green (whole project, also the existing intake tests).

### Step 7: MAF Evidence executor and workflow
**Goal:** the analysis workflow starts with a deterministic `EvidenceExecutor` that calls `IEvidenceCollector`; a runner executes the workflow for one incident.

**Setup**
- `Directory.Packages.props` (modified, new `Workflows` group): `<PackageVersion Include="Microsoft.Agents.AI.Workflows" Version="1.28.0" />`.
- `src/Workflows/AlertIntake.AnalysisWorkflow/AlertIntake.AnalysisWorkflow.csproj` (modified): package reference + project reference to Application.
- `tests/AlertIntake.AnalysisWorkflow.UnitTests/AlertIntake.AnalysisWorkflow.UnitTests.csproj` (new): references AnalysisWorkflow + NSubstitute; add to `AlertIntake.slnx`.

**Unit tests first** — `tests/AlertIntake.AnalysisWorkflow.UnitTests/Evidence/EvidenceExecutorTests.cs` (new)
```csharp
public sealed class EvidenceExecutorTests
{
    [Fact]
    public async Task GivenCollectedEvidence_WhenHandle_ThenReturnsSuccessResultWithEvidence()
    {
        // Arrange
        var evidence = LogEvidence.NoLogsFound(_now);
        _collector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(evidence);

        // Act
        var result = await _sut.HandleAsync(new AnalysisRequest(_incidentId), _context, CancellationToken.None);

        // Assert
        result.ShouldBe(new EvidenceStepResult(_incidentId, evidence, Error: null));
    }

    [Fact]
    public async Task GivenCollectorError_WhenHandle_ThenReturnsResultWithError()
    {
        // Arrange
        var error = new ErrorDto(EvidenceErrors.LogSourceUnavailableCode, "Seq is unreachable.", new Dictionary<string, string[]>(StringComparer.Ordinal));
        _collector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(error);

        // Act
        var result = await _sut.HandleAsync(new AnalysisRequest(_incidentId), _context, CancellationToken.None);

        // Assert
        result.Evidence.ShouldBeNull();
        result.Error.ShouldBe(error);
    }

    #region Arrange
    private readonly DateTimeOffset _now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);
    private readonly Guid _incidentId = Guid.NewGuid();
    private readonly IEvidenceCollector _collector = Substitute.For<IEvidenceCollector>();
    private readonly IWorkflowContext _context = Substitute.For<IWorkflowContext>();
    private readonly EvidenceExecutor _sut;

    public EvidenceExecutorTests()
    {
        _sut = new EvidenceExecutor(_collector);
    }
    #endregion
}
```

`tests/AlertIntake.AnalysisWorkflow.UnitTests/AnalysisWorkflowRunnerTests.cs` (new): runs the real in-process workflow with a substituted `IEvidenceCollector` and checks the output.
```csharp
[Fact]
public async Task GivenIncident_WhenRun_ThenWorkflowOutputsEvidenceStepResult()
{
    // Arrange
    var evidence = LogEvidence.NoLogsFound(_now);
    _collector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(evidence);

    // Act
    var result = await _sut.RunAsync(_incidentId, CancellationToken.None);

    // Assert
    result.ShouldBe(new EvidenceStepResult(_incidentId, evidence, Error: null));
}
```

**Implementation** (check the exact MAF 1.28 API — `Executor<TIn, TOut>`, `WorkflowBuilder`, `InProcessExecution`, output events — against the package before writing; keep the shape below)
- `src/Workflows/AlertIntake.AnalysisWorkflow/DTOs/AnalysisRequest.cs` (new): `record AnalysisRequest(Guid IncidentId)`.
- `src/Workflows/AlertIntake.AnalysisWorkflow/DTOs/EvidenceStepResult.cs` (new): `record EvidenceStepResult(Guid IncidentId, LogEvidence? Evidence, ErrorDto? Error)`.
- `src/Workflows/AlertIntake.AnalysisWorkflow/Evidence/EvidenceExecutor.cs` (new):
  ```csharp
  public sealed class EvidenceExecutor(IEvidenceCollector collector) : Executor<AnalysisRequest, EvidenceStepResult>("Evidence")
  {
      public override async ValueTask<EvidenceStepResult> HandleAsync(AnalysisRequest message, IWorkflowContext context, CancellationToken cancellationToken = default)
      {
          var outcome = await collector.CollectAsync(message.IncidentId, cancellationToken).ConfigureAwait(false);
          if (outcome.TryPickT1(out var error, out var evidence))
          {
              return new EvidenceStepResult(message.IncidentId, Evidence: null, error);
          }

          return new EvidenceStepResult(message.IncidentId, evidence, Error: null);
      }
  }
  ```
- `src/Workflows/AlertIntake.AnalysisWorkflow/AnalysisWorkflowFactory.cs` (new): `new WorkflowBuilder(evidenceExecutor).WithOutputFrom(evidenceExecutor).Build()`. The diagnosis executor will be added as the next edge in a later feature.
- `src/Workflows/AlertIntake.AnalysisWorkflow/Services/IAnalysisWorkflowRunner.cs` + `Services/Implementations/AnalysisWorkflowRunner.cs` (new): builds the workflow, runs it in process with `new AnalysisRequest(id)`, returns the `EvidenceStepResult` output.
- `src/Workflows/AlertIntake.AnalysisWorkflow/DependencyInjection.cs` (new): `AddAnalysisWorkflow()` registers `EvidenceExecutor` and `IAnalysisWorkflowRunner`.

**Verify:** `dotnet test tests/AlertIntake.AnalysisWorkflow.UnitTests` green; `dotnet build AlertIntake.slnx` green with no new warnings.

### Step 8: New incident announces itself
**Goal:** saving a new incident enqueues its id in the background queue; duplicates, resolved alerts and invalid batches enqueue nothing.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Alerts/AlertIntakeServiceTests.cs` (modified; `_queue = Substitute.For<IIncidentQueue>()` is added to `#region Arrange` and passed to the service)
```csharp
[Fact]
public void GivenFiringAlert_WhenIntake_ThenEnqueuesCreatedIncidentAfterSavingIt()
{
    // Arrange
    Incident? saved = null;
    _repository.TryAddOpen(Arg.Do<Incident>(incident => saved = incident)).Returns(true);

    // Act
    _sut.Intake(new AlertBatchDto([Alert("a")]));

    // Assert
    Received.InOrder(() =>
    {
        _repository.TryAddOpen(saved!);
        _queue.Enqueue(saved!.Id);
    });
    _queue.Received(1).Enqueue(Arg.Any<Guid>());
}

[Fact]
public void GivenOpenIncidentExists_WhenIntakeSameFingerprint_ThenEnqueuesNothing()
{
    // Arrange
    _repository.TryAddOpen(Arg.Any<Incident>()).Returns(false);

    // Act
    _sut.Intake(new AlertBatchDto([Alert("a")]));

    // Assert
    _queue.DidNotReceive().Enqueue(Arg.Any<Guid>());
}

[Fact]
public void GivenResolvedAlert_WhenIntake_ThenEnqueuesNothing()
{
    // Act
    _sut.Intake(new AlertBatchDto([Alert("a", AlertStatus.Resolved)]));

    // Assert
    _queue.DidNotReceive().Enqueue(Arg.Any<Guid>());
}
```

**Implementation**
- `src/Core/AlertIntake.Application/Incidents/Services/IIncidentQueue.cs` (new):
  ```csharp
  /// <summary>Hands ids of newly saved incidents to the background worker. In memory; lost on restart.</summary>
  public interface IIncidentQueue
  {
      void Enqueue(Guid incidentId);

      IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken);
  }
  ```
- `src/Core/AlertIntake.Application/Incidents/Services/Implementations/InMemoryIncidentQueue.cs` (new): thin wrapper over an unbounded `Channel<Guid>` with a single reader. Unbounded keeps `Enqueue` non-blocking; entries are ids only, and the incident store is unbounded as well. No unit tests: it only delegates to the framework.
- `src/Core/AlertIntake.Application/Alerts/Services/Implementations/AlertIntakeService.cs` (modified): new `IIncidentQueue queue` constructor parameter; `queue.Enqueue(incident.Id)` inside the successful `TryAddOpen` branch.
- `src/Core/AlertIntake.Application/DependencyInjection.cs` (modified): register `IIncidentQueue` as a singleton.

**Verify:** `dotnet test tests/AlertIntake.Application.UnitTests` green.

### Step 9: Background worker starts the workflow
**Goal:** `AnalysisWorker` reads the queue and runs the workflow once per incident. An unexpected failure marks that incident as needing a human and does not stop the next ones.

**Unit tests first** — `tests/AlertIntake.AnalysisWorkflow.UnitTests/AnalysisWorkerTests.cs` (new). `IIncidentQueue.ReadAllAsync` is stubbed with a finite async sequence, so the worker finishes by itself; `IAnalysisWorkflowRunner` and `IIncidentRepository` are substitutes.
```csharp
[Fact]
public async Task GivenQueuedIncidents_WhenExecute_ThenRunsWorkflowOncePerIncident()
{
    // Arrange
    Enqueued(_first.Id, _second.Id);

    // Act
    await RunToEndAsync();

    // Assert
    await _runner.Received(1).RunAsync(_first.Id, Arg.Any<CancellationToken>());
    await _runner.Received(1).RunAsync(_second.Id, Arg.Any<CancellationToken>());
}

[Fact]
public async Task GivenWorkflowThrows_WhenExecute_ThenMarksNeedsHumanAndProcessesNextIncident()
{
    // Arrange
    Enqueued(_first.Id, _second.Id);
    _runner.RunAsync(_first.Id, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));

    // Act
    await RunToEndAsync();

    // Assert
    _repository.Received(1).TryReplace(_first, Arg.Is<Incident>(i => i.Status == IncidentStatus.NeedsHuman && i.NeedsHumanReason == "Analysis workflow failed."));
    await _runner.Received(1).RunAsync(_second.Id, Arg.Any<CancellationToken>());
}
```
`RunToEndAsync` calls `StartAsync` and awaits `ExecuteTask`.

**Implementation**
- `Directory.Packages.props` (modified, `Workflows` group): `Microsoft.Extensions.Hosting.Abstractions` `10.0.15`; version-less reference in the workflow project.
- `src/Workflows/AlertIntake.AnalysisWorkflow/AnalysisWorker.cs` (new):
  ```csharp
  public sealed class AnalysisWorker(
      IIncidentQueue queue,
      IAnalysisWorkflowRunner runner,
      IIncidentRepository repository,
      ILogger<AnalysisWorker> logger) : BackgroundService
  {
      protected override async Task ExecuteAsync(CancellationToken stoppingToken)
      {
          await foreach (var incidentId in queue.ReadAllAsync(stoppingToken).ConfigureAwait(false))
          {
              await ProcessAsync(incidentId, stoppingToken).ConfigureAwait(false);
          }
      }
  }
  ```
  - `ProcessAsync` runs the workflow and logs the incident id plus the evidence status or error code, never log or alert content.
  - Cancellation caused by `stoppingToken` is not a failure and is rethrown.
  - Any other exception is the last-resort boundary: log it, then `MarkNeedsHuman("Analysis workflow failed.")` through `TryReplace`. No retry.
  - A provider error is already handled by the collector (step 5), so the worker only logs its code.
  - Incidents are processed one at a time.
- `src/Workflows/AlertIntake.AnalysisWorkflow/DependencyInjection.cs` (modified): `AddHostedService<AnalysisWorker>()`.

**Verify:** `dotnet test tests/AlertIntake.AnalysisWorkflow.UnitTests` green.

### Step 10: Wire the whole flow in the API
**Goal:** `POST /alerts/alertmanager` → incident saved → `202` → worker → workflow → evidence on the incident, with no manual trigger.

**Integration tests first** — `tests/AlertIntake.Api.IntegrationTests/LogEvidenceFlowTests.cs` (new)
- `ApiFactory : WebApplicationFactory<Program>` (new) replaces `ILogSource` with a substitute through `ConfigureTestServices`; by default it returns no logs. `AlertmanagerEndpointTests` (modified) uses it too, so no test calls a real Seq.
- The project gets an NSubstitute reference.
- A helper polls `IIncidentRepository` until the incident meets a condition, with a 5 s timeout.
```csharp
[Fact]
public async Task GivenFiringAlertAndLogs_WhenPostAlert_ThenIncidentGetsRedactedEvidence() { ... }   // Collected, secret redacted

[Fact]
public async Task GivenLogSourceUnavailable_WhenPostAlert_Then202AndIncidentNeedsHuman() { ... }

[Fact]
public async Task GivenLogSourceStillResponding_WhenPostAlert_Then202WithoutWaiting() { ... }         // source blocked on a TaskCompletionSource

[Fact]
public async Task GivenSameAlertSentTwice_WhenPostAlerts_ThenLogsQueriedOnce() { ... }
```

**Implementation**
- `src/Api/AlertIntake.Api/AlertIntake.Api.csproj` (modified): project references to Infrastructure and AnalysisWorkflow.
- `src/Api/AlertIntake.Api/Program.cs` (modified): `AddInfrastructure(builder.Configuration)`, `AddAnalysisWorkflow()`, `AddOptions<EvidenceOptions>().BindConfiguration("Evidence")`. No new endpoint.
- `src/Api/AlertIntake.Api/appsettings.json` (modified): `"Seq": { "BaseUrl": "http://localhost:5341/" }` and `"Evidence"` with the defaults. No API key in the file.

**Verify:** `dotnet test AlertIntake.slnx` green.

## Success criteria coverage

| Success criterion | Covered by (step / test) |
|-------------------|--------------------------|
| Matching logs from that service and time window only | Step 2 / `GivenServiceAndStartsAt_WhenCreate_ThenQueryHasServiceWindowLevelAndLimit`; Step 5 / `GivenIncident_WhenCollect_ThenQueriesWithWindowAroundStartsAt`; Step 6 / `GivenQuery_WhenQueryAsync_ThenRequestsEventsWithFilterWindowAndCount` |
| Query only from whitelisted labels and start time | Step 2 / `GivenNonWhitelistedLabels_WhenCreate_ThenTheyAreNotPartOfQuery`, `GivenServiceWithForbiddenCharacters_WhenCreate_ThenLabelValueInvalidError` |
| Logs never exceed line and size limits | Step 4 / `GivenMoreEntriesThanMaxLines_...`, `GivenLongLine_...`, `GivenTotalSizeOverMaxBytes_...` |
| Secrets and personal data redacted in stored evidence | Step 3 / `GivenSensitiveValue_WhenRedact_ThenValueReplacedWithTypedMarker`; Step 5 / `GivenLogsFound_WhenCollect_ThenSavesRedactedCollectedEvidence` |
| No logs → "no logs found", incident continues | Step 5 / `GivenNoLogs_WhenCollect_ThenSavesNoLogsFoundEvidence` |
| Missing required label → not collectable with reason, no query | Step 5 / `GivenIncidentWithoutServiceLabel_WhenCollect_ThenSavesNotCollectableAndDoesNotQuery` |
| Provider error → no retry, needs human with reason | Step 5 / `GivenLogSourceError_WhenCollect_ThenMarksNeedsHumanAndReturnsError` (single `QueryAsync` call); Step 6 / `GivenServerError_...`, `GivenUnreachableSeq_...` |
| Second provider without changing the evidence step | Design: `ILogSource` in Application, only `AddInfrastructure` registers Seq; Step 5 tests run without any provider |
| Each new incident starts the workflow once; duplicates and resolved alerts do not | Step 8 / `GivenFiringAlert_...`, `GivenOpenIncidentExists_...`, `GivenResolvedAlert_...`; Step 10 / `GivenSameAlertSentTwice_WhenPostAlerts_ThenLogsQueriedOnce` |
| Sender acknowledged without waiting for the workflow | Step 10 / `GivenLogSourceStillResponding_WhenPostAlert_Then202WithoutWaiting` |
| Failed run does not stop later incidents | Step 9 / `GivenWorkflowThrows_WhenExecute_ThenMarksNeedsHumanAndProcessesNextIncident` |

## Risks and mitigations
- MAF 1.28 API differs from the snippets → step 7 starts by checking the package API; the executor only delegates, so the change stays local.
- New packages raise warnings (NU/analyzers) under `TreatWarningsAsErrors` → add one package at a time and build after each; fix, do not suppress.
- Redaction misses a pattern → patterns are unit tested; extend the list as findings appear.
- Regex catastrophic backtracking → `GeneratedRegex` with a 100 ms timeout (MA0009); on timeout fail closed with `[REDACTED:timeout]`.
- Real apps log the service under a different Seq property (e.g. OTLP `service.name` resource attribute) than the assumed `service` → keep the property name in `SeqOptions` (`ServiceProperty`, default `service`) if the open question resolves that way.
- `Incident` replace race (two concurrent collections) → `TryReplace` compare-and-swap; the loser gets `incidents.concurrent_update`.
- The workflow starts right after the save, so `startsAt + 5 min` may be in the future → only logs already in Seq are collected; accepted in the business exploration.
- One slow Seq query delays the following incidents (one at a time) → set a short `HttpClient` timeout in `AddInfrastructure`; a timeout counts as a provider error.
- An incident marked `NeedsHuman` stays in the store → a repeated alert with the same fingerprint is still a duplicate and does not restart the workflow.
- README still says "up to 3 attempts" and has no Seq/Infrastructure → README update deferred by the user's decision; flag it when the feature is done.

## Open questions
- Which Seq property carries the service name for logs from real applications (OTLP `service.name` vs. `service`)? Decide before the step 6 filter is final.
- `QueryHelpers` vs `HttpUtility` for parsing the request in the step 6 tests (avoid a new package if possible).
- README update (MVP order, Seq, Infrastructure project, the rejected 3-attempt rule) is deferred; the user will do it.
