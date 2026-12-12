# Log retrieval: implementation plan

## Overview
- **Goal:** one use case that returns a service's logs around a given moment: validated request, redacted, size-limited, newest first.
- **Readiness today:** Partial. Application conventions, FluentValidation, `OneOf`/`ErrorDto` and the typed `HttpClient` pattern exist. There is no log abstraction, no options and no Infrastructure project.
- **Approach:**
  - New `Logs` area in Application with `ILogRetrievalService` as the entry point and `ILogSource` as the provider abstraction.
  - Plain DTOs only. No entity, no `Incident`, no repository.
  - `SeqLogSource` in a new `AlertIntake.Infrastructure` project.
  - First caller: `GET /logs` in the API, available in every environment. `log-evidence` will later call `ILogRetrievalService` directly, not over HTTP.

## Architecture

```mermaid
flowchart LR
    CL[API client] -- "GET /logs" --> EP
    subgraph Api [AlertIntake.Api]
        EP[Logs endpoint]
    end
    EP -- GetLogsDto --> SVC
    LE["log-evidence (later)"] -.-> SVC
    subgraph App [AlertIntake.Application / Logs]
        SVC[LogRetrievalService] --> V[GetLogsValidator]
        SVC --> M["ToLogQuery()"]
        SVC --> SRC[[ILogSource]]
        SVC --> RD[LogRedactor]
        SVC --> TR[LogTrimmer]
    end
    subgraph Infra [AlertIntake.Infrastructure]
        SEQ[SeqLogSource]
    end
    SEQ -. implements .-> SRC
    SEQ -- "GET /api/events" --> S[(Seq)]
    SVC -- "LogsDto or ErrorDto" --> EP
```

## Steps

### Step 1: Request and its validation
**Goal:** only a request with a safe service, environment and moment can reach the provider.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Logs/GetLogsValidatorTests.cs` (new)
```csharp
[Fact]
public void GivenValidRequest_WhenValidate_ThenNoErrors() { ... }          // "orders-api.v1", "staging"

[Fact]
public void GivenNoEnvironment_WhenValidate_ThenNoErrors() { ... }

[Theory]
[InlineData("")]
[InlineData(" ")]
public void GivenBlankService_WhenValidate_ThenServiceRequiredError(string service) { ... }

[Theory]
[InlineData("orders' or 1=1")]
[InlineData("a b")]
[InlineData("orders\n")]
public void GivenServiceWithForbiddenCharacters_WhenValidate_ThenServiceInvalidError(string service)
{
    // Act
    var result = _sut.TestValidate(new GetLogsDto(service, Environment: null, _at));

    // Assert
    result.ShouldHaveValidationErrorFor(request => request.Service).WithErrorCode(LogErrors.ServiceInvalidCode);
}

[Fact]
public void GivenEnvironmentWithForbiddenCharacters_WhenValidate_ThenEnvironmentInvalidError() { ... }

[Fact]
public void GivenDefaultMoment_WhenValidate_ThenMomentRequiredError() { ... }
```

**Implementation** (namespace `AlertIntake.Application.Logs`, folder `src/Core/AlertIntake.Application/Logs/`, all new)
- `DTOs/GetLogsDto.cs`: `record GetLogsDto(string Service, string? Environment, DateTimeOffset At)`.
- `LogErrors.cs`: `logs.service_required`, `logs.service_invalid`, `logs.environment_invalid`, `logs.moment_required`, `logs.invalid_request`, `logs.source_unavailable`.
- `DTOs/Validators/GetLogsValidator.cs`: allowed characters `^[A-Za-z0-9._-]{1,128}\z`, from a `[GeneratedRegex]` with a 100 ms timeout. `\z` instead of `$`, because `$` accepts a trailing newline. Every rule has `WithErrorCode` and `WithMessage`. Registered by the existing assembly scan.
- `.gitignore` (modified): `!src/**/Logs/` and `!tests/**/Logs/`, because the `[Ll]ogs/` rule would keep the new code out of commits.

**Verify:** `dotnet test tests/AlertIntake.Application.UnitTests --filter "FullyQualifiedName~GetLogsValidatorTests"` green.

### Step 2: Redaction
**Goal:** replace secrets and personal data in log messages with `[REDACTED:<type>]`.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Logs/LogRedactorTests.cs` (new)
```csharp
[Theory]
[InlineData("Authorization: Bearer abc.def-123", "Authorization: Bearer [REDACTED:token]")]
[InlineData("jwt eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.sig_part-1 used", "jwt [REDACTED:jwt] used")]
[InlineData("login failed password=hunter2 for user", "login failed password=[REDACTED:secret] for user")]
[InlineData("got \"password\": \"hunter2\" in body", "got \"password\": \"[REDACTED:secret]\" in body")]
[InlineData("access_token=abc123&x=1", "access_token=[REDACTED:secret]&x=1")]
[InlineData("Server=db;User Id=sa;Password=P@ss;", "Server=db;User Id=sa;Password=[REDACTED:secret];")]
[InlineData("mail to jan.kowalski@example.com sent", "mail to [REDACTED:email] sent")]
[InlineData("client 10.0.12.7 timed out", "client [REDACTED:ip] timed out")]
[InlineData("card 4111 1111 1111 1111 declined", "card [REDACTED:card] declined")]
public void GivenSensitiveValue_WhenRedact_ThenReplacedWithTypedMarker(string message, string expected)
{
    // Act
    var result = _sut.Redact([Entry(message)]);

    // Assert
    result.ShouldBe([Entry(expected)]);
}

[Theory]
[InlineData("Order 42 failed with status 500")]
[InlineData("Started at 1765533600000")]
public void GivenPlainMessage_WhenRedact_ThenUnchanged(string message) { ... }
```

**Implementation**
- `DTOs/LogEntryDto.cs` (new): `record LogEntryDto(DateTimeOffset Timestamp, string Level, string Message)`.
- `Services/Implementations/LogRedactor.cs` (new): `IReadOnlyList<LogEntryDto> Redact(IReadOnlyList<LogEntryDto> entries)`. Patterns are `[GeneratedRegex]` with a 100 ms timeout and `ExplicitCapture`, applied in this order: JWT, Bearer, secret key=value, e-mail, card (14-19 digits), IPv4.
  ```csharp
  [GeneratedRegex("""(?<key>[\w-]*(?:password|passwd|pwd|secret|api[_-]?key|access[_-]?key|token))(?<sep>"?\s*[=:]\s*"?)[^\s"';,&]+""",
      RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 100)]
  private static partial Regex SecretKeyValue();
  ```
- On `RegexMatchTimeoutException` the whole message becomes `[REDACTED:timeout]`: an unchecked message never leaves the use case.
- `LogRedactor` and `LogTrimmer` are pure helpers without interfaces; the service tests use the real ones.

**Verify:** `dotnet test tests/AlertIntake.Application.UnitTests --filter "FullyQualifiedName~LogRedactorTests"` green.

### Step 3: Size limits
**Goal:** newest entries first, within `MaxLines`, `MaxLineLength` and `MaxBytes`, with a flag when anything was cut.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Logs/LogTrimmerTests.cs` (new)
```csharp
[Fact]
public void GivenMoreEntriesThanMaxLines_WhenTrim_ThenKeepsNewestAndMarksTruncated()
{
    // Arrange
    var entries = Enumerable.Range(0, 5).Select(i => Entry($"m{i}", _now.AddSeconds(i))).ToArray();

    // Act
    var result = Trimmer(maxLines: 2).Trim(entries);

    // Assert
    result.Entries.Select(entry => entry.Message).ShouldBe(["m4", "m3"]);
    result.Truncated.ShouldBeTrue();
}

[Fact]
public void GivenLineOverMaxLength_WhenTrim_ThenLineCutAndMarkedTruncated() { ... }

[Fact]
public void GivenTotalOverMaxBytes_WhenTrim_ThenStaysWithinLimitAndMarkedTruncated() { ... }   // UTF-8 bytes, multi-byte characters

[Fact]
public void GivenEntriesWithinLimits_WhenTrim_ThenAllKeptNewestFirstAndNotTruncated() { ... }

[Fact]
public void GivenNoEntries_WhenTrim_ThenEmptyAndNotTruncated() { ... }
```

**Implementation**
- `Directory.Packages.props` and `AlertIntake.Application.csproj` (modified): `Microsoft.Extensions.Options` `10.0.15`.
- `LogOptions.cs` (new, section `Logs`): `WindowBefore` 15 min, `WindowAfter` 5 min, `MinimumLevel` Warning, `MaxLines` 200, `MaxLineLength` 2000, `MaxBytes` 32768.
- `Enums/LogSeverity.cs` (new): `Verbose`, `Debug`, `Information`, `Warning`, `Error`, `Fatal`.
- `DTOs/LogsDto.cs` (new): `record LogsDto(IReadOnlyList<LogEntryDto> Entries, bool Truncated)`.
- `Services/Implementations/LogTrimmer.cs` (new): `LogsDto Trim(IReadOnlyList<LogEntryDto> entries)`.

**Verify:** `dotnet test tests/AlertIntake.Application.UnitTests --filter "FullyQualifiedName~LogTrimmerTests"` green.

### Step 4: The use case
**Goal:** `LogRetrievalService` connects validate → query → redact → trim.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Logs/LogRetrievalServiceTests.cs` (new). Substitutes: `ILogSource`, `IValidator<GetLogsDto>`.
```csharp
[Fact]
public async Task GivenLogs_WhenGet_ThenReturnsRedactedLogs()
{
    // Arrange
    SourceReturns(new LogBatchDto([new LogEntryDto(_at, "Error", "password=hunter2 failed")]));

    // Act
    var result = await _sut.GetAsync(_request, CancellationToken.None);

    // Assert
    result.AsT0.Entries.ShouldHaveSingleItem().Message.ShouldBe("password=[REDACTED:secret] failed");
}

[Fact]
public async Task GivenRequest_WhenGet_ThenQueriesWindowAroundMomentAndOneLineOverLimit()
{
    // Arrange
    SourceReturns(new LogBatchDto([]));

    // Act
    await _sut.GetAsync(_request, CancellationToken.None);

    // Assert
    await _source.Received(1).QueryAsync(
        new LogQueryDto("orders", "staging", _at.AddMinutes(-15), _at.AddMinutes(5), LogSeverity.Warning, 201),
        Arg.Any<CancellationToken>());
}

[Fact]
public async Task GivenNoLogs_WhenGet_ThenReturnsEmptyResult() { ... }

[Fact]
public async Task GivenInvalidRequest_WhenGet_ThenInvalidRequestErrorAndSourceNotQueried() { ... }

[Fact]
public async Task GivenSourceError_WhenGet_ThenReturnsErrorAfterSingleQuery() { ... }

#region Arrange
private void SourceReturns(OneOf<LogBatchDto, ErrorDto> outcome) =>
    _source.QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>()).Returns(outcome);
#endregion
```

**Implementation** (all new unless marked)
- `DTOs/LogQueryDto.cs`: `record LogQueryDto(string Service, string? Environment, DateTimeOffset From, DateTimeOffset To, LogSeverity MinimumLevel, int MaxLines)`.
- `DTOs/LogBatchDto.cs`: `record LogBatchDto(IReadOnlyList<LogEntryDto> Entries)`, the raw provider result. A record, because `OneOf` has no implicit conversion from interface types.
- `Mappers/LogsMappingExtensions.cs`: `GetLogsDto.ToLogQuery(LogOptions)`. It asks for `MaxLines + 1`, so the trimmer can tell "exactly at the limit" from "there was more".
- `Services/ILogSource.cs`: `Task<OneOf<LogBatchDto, ErrorDto>> QueryAsync(LogQueryDto query, CancellationToken cancellationToken)`.
- `Services/ILogRetrievalService.cs`, `Services/Implementations/LogRetrievalService.cs`:
  ```csharp
  public async Task<OneOf<LogsDto, ErrorDto>> GetAsync(GetLogsDto request, CancellationToken cancellationToken)
  {
      var validation = validator.Validate(request);
      if (!validation.IsValid)
      {
          return validation.ToErrorDto(LogErrors.InvalidRequestCode, "Log request is invalid.");
      }

      var outcome = await source.QueryAsync(request.ToLogQuery(options.Value), cancellationToken).ConfigureAwait(false);
      if (outcome.TryPickT1(out var error, out var batch))
      {
          return error;
      }

      return trimmer.Trim(redactor.Redact(batch.Entries));
  }
  ```
  Redaction runs before trimming: cutting first could split a secret so that its pattern no longer matches.
- `src/Core/AlertIntake.Application/DependencyInjection.cs` (modified): register the service, `LogRedactor`, `LogTrimmer` and `AddOptions<LogOptions>()`.

**Verify:** `dotnet test tests/AlertIntake.Application.UnitTests` green.

### Step 5: Seq provider
**Goal:** `SeqLogSource` implements `ILogSource` over the Seq HTTP API.

**Setup:** new `src/Infrastructure/AlertIntake.Infrastructure` (references Application; `Microsoft.Extensions.Http` and `Microsoft.Extensions.Options.ConfigurationExtensions` `10.0.15`) and `tests/AlertIntake.Infrastructure.UnitTests`; add both with `dotnet sln AlertIntake.slnx add`.

**Check first:** the Seq request parameters, filter syntax and response shape below are written from memory. Confirm them in the Seq API documentation before writing the code.

**Unit tests first** — `tests/AlertIntake.Infrastructure.UnitTests/Logs/Seq/SeqMappingExtensionsTests.cs` (new). Only the pure mapping is tested here.
```csharp
[Fact]
public void GivenQuery_WhenToSeqFilter_ThenFiltersByServiceEnvironmentAndLevels()
{
    // Act
    var filter = _query.ToSeqFilter(new SeqOptions());

    // Assert
    filter.ShouldBe("service = 'orders' and environment = 'staging' and @Level in ['Warning', 'Error', 'Fatal', 'Critical']");
}

[Fact]
public void GivenNoEnvironment_WhenToSeqFilter_ThenFilterHasNoEnvironment() { ... }

[Fact]
public void GivenConfiguredServiceProperty_WhenToSeqFilter_ThenFilterUsesIt() { ... }

[Fact]
public void GivenEventWithException_WhenToLogEntry_ThenMessageContainsException() { ... }

[Fact]
public void GivenEventWithoutOptionalFields_WhenToLogEntry_ThenUsesSafeDefaults() { ... }
```

**No tests for `SeqLogSource` itself:** it is an HTTP client, so it belongs to integration tests (`testing.md`), and the user decided not to write those for now. It stays thin: send the request, map the result or the error.

**Implementation** (folder `src/Infrastructure/AlertIntake.Infrastructure/`, all new)
- `Logs/Seq/SeqOptions.cs` (section `Seq`): `BaseUrl`, optional `ApiKey` (never committed), `Timeout` 10 s, `ServiceProperty` (default `service`) and `EnvironmentProperty` (default `environment`).
- `Logs/Seq/DTOs/SeqEventDto.cs`: properties that Seq may omit are nullable and mapped to safe defaults.
- `Logs/Seq/Mappers/SeqMappingExtensions.cs`: `LogQueryDto.ToSeqFilter(SeqOptions)` and `SeqEventDto.ToLogEntry()`. The filter also includes `Critical`, the name .NET uses for Fatal over OpenTelemetry. Values can go into the filter because step 1 allows only safe characters.
- `Logs/Seq/SeqLogSource.cs`: HTTP error, unreachable, timeout or unreadable body → `logs.source_unavailable`. Cancellation requested by the caller is not treated as a provider error. Messages contain no URL, key or response body.
- `DependencyInjection.cs`: `AddInfrastructure(IConfiguration)` registers the typed client with base address, timeout, optional `X-Seq-ApiKey` and a 5 MB response limit.

**Verify:** `dotnet test AlertIntake.slnx` green.

### Step 6: API endpoint
**Goal:** `GET /logs?service=orders&environment=staging&at=2026-12-12T10:00:00Z` calls the use case.

| Result | Response |
|--------|----------|
| Logs or no logs | `200` with `entries` (may be empty) and `truncated` |
| Invalid request | `400` problem details, `code = logs.invalid_request` |
| Provider unavailable | `503` problem details, `code = logs.source_unavailable` |

**No tests for the endpoint:** the user decided not to write them in this feature. The endpoint stays thin: map the request, call the use case, map the result. It is verified by the manual checks below.

**Implementation**
- `src/Api/AlertIntake.Api/AlertIntake.Api.csproj` (modified): reference to Infrastructure.
- `src/Api/AlertIntake.Api/Logs/DTOs/LogsResponseDto.cs`, `LogEntryResponseDto.cs` (new).
- `src/Api/AlertIntake.Api/Logs/Mappers/LogsMappingExtensions.cs` (new): `LogsDto.ToResponse()` and `ErrorDto.ToLogsProblem()`; `logs.source_unavailable` → `503` with `code`, anything else → the existing `ToValidationProblem()`.
- `src/Api/AlertIntake.Api/Program.cs` (modified): `AddInfrastructure(builder.Configuration)`, `AddOptions<LogOptions>().BindConfiguration("Logs")` and:
  ```csharp
  app.MapGet("/logs", async (string? service, string? environment, DateTimeOffset? at, ILogRetrievalService logs, CancellationToken cancellationToken) =>
  {
      var outcome = await logs.GetAsync(new GetLogsDto(service ?? string.Empty, environment, at ?? default), cancellationToken).ConfigureAwait(false);
      if (outcome.TryPickT1(out var error, out var result))
      {
          return error.ToLogsProblem();
      }

      return Results.Ok(result.ToResponse());
  });
  ```
  Parameters are nullable so that a missing value gets our validation error with a `code`, not the framework's `400`.
- `src/Api/AlertIntake.Api/appsettings.json` (modified): `Seq:BaseUrl` = `http://localhost:5341/` and the `Logs` defaults. An API key goes to user secrets or environment variables, never to this file.

**Verify:** `dotnet build AlertIntake.slnx` and `dotnet test AlertIntake.slnx` green (existing tests still pass with the new registrations).

**Manual checks against a real Seq** (the only verification of the endpoint and `SeqLogSource` for now), with `GET http://localhost:5068/logs?service=<service>&at=<time>`:
1. Logs of the service inside the window come back; other services, older logs and levels below Warning do not.
2. A service without logs → `200` with an empty list.
3. Seq stopped → `503` with `logs.source_unavailable`.
4. No `service`, or no `at` → `400` with `logs.invalid_request`.
5. A log containing `password=test123` → comes back as `password=[REDACTED:secret]`.

## Success criteria coverage

| Success criterion | Covered by |
|-------------------|------------|
| Only the service, environment and window asked for | Step 4 / `GivenRequest_WhenGet_ThenQueriesWindow...`; Step 5 / `GivenQuery_WhenToSeqFilter_...`; time window and count sent to Seq: manual check in step 6 |
| Missing or unsafe values rejected, provider not queried | Step 1 / validator tests; Step 4 / `GivenInvalidRequest_...` |
| Within limits, caller told about cuts | Step 3 / all tests |
| Secrets and personal data redacted | Step 2 / `GivenSensitiveValue_...`; Step 4 / `GivenLogs_...` |
| No logs → empty success | Step 4 / `GivenNoLogs_...` |
| Provider error or timeout → code, no retry | Step 4 / `GivenSourceError_...`; detecting the error in `SeqLogSource`: manual check 3 in step 6 |
| API client gets logs, `400` or `503` with a code | Manual checks 1-4 in step 6 |
| Second provider without changing the use case | `ILogSource`; step 4 tests run without Seq |

## Risks and mitigations
- `SeqLogSource` and `GET /logs` have no automated tests, so a wrong assumption about the Seq API, broken error handling or a wrong status code would not be caught → check the documentation first, do the manual checks in step 6, add integration tests later.
- Redaction misses a pattern, or hides a harmless number (a 14-19 digit id looks like a card) → extend or tune the tested pattern list.
- `GET /logs` has no authentication, so anyone with network access can read redacted logs of any service → trusted network only (accepted by the user); authentication is a planned separate feature.

## Open questions
- The user's Seq keeps the service name in `Application`; the default stays `service` for now (user's decision), so `GET /logs` finds those logs only with `Seq:ServiceProperty` = `Application`.
- README update is deferred by the user's decision.
