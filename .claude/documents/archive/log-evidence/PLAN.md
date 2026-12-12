# Log evidence: implementation plan

## Overview
- **Goal:** a newly saved incident automatically starts the analysis workflow, whose first step saves the affected service's logs on the incident; the result is visible in the single-alert API answer and the Alerts tab.
- **Readiness today:** Partial. Intake and `ILogRetrievalService` are ready; the workflow project is empty, and there is no background processing and no evidence on the incident.
- **Approach:**
  - Walking skeleton first: intake → queue → worker → MAF workflow with an empty step, then fill the step.
  - Evidence rules live in Application (`EvidenceCollector`); the MAF executor stays thin.
  - Worker, processor, runner and executor live in `AlertIntake.AnalysisWorkflow`.
  - No model call and no code access in this feature.

## Architecture

```mermaid
flowchart LR
    AM[Alert source] --> EP["POST /alerts/alertmanager"]
    EP --> IN[AlertIntakeService]
    IN -- "1. TryAddOpen" --> REPO[(IIncidentRepository)]
    IN -- "2. Enqueue id" --> Q[[IIncidentQueue]]
    Q --> W[AnalysisWorker]
    W --> P[IncidentProcessor]
    P --> R[AnalysisRunner]
    R --> X[EvidenceExecutor]
    X --> C[EvidenceCollector]
    C --> L[ILogRetrievalService]
    C -- TryReplace --> REPO
```

Project references: `Api → AnalysisWorkflow → Application`. Application references neither.

Before step 1: commit the current uncommitted work and create a feature branch (via `gitter`, only when the user asks).

## Steps

### Step 1: Signal a new incident
**Goal:** intake puts the id of every newly stored incident on an in-memory queue, exactly once.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Alerts/AlertIntakeServiceTests.cs` (modified)
```csharp
[Fact]
public void GivenNewAlert_WhenIntake_ThenEnqueuesIncident()
{
    // Arrange
    Incident? stored = null;
    _repository.TryAddOpen(Arg.Do<Incident>(i => stored = i)).Returns(true);

    // Act
    _sut.Intake(new AlertBatchDto([Alert("a")]));

    // Assert
    _queue.Received(1).Enqueue(stored.ShouldNotBeNull().Id);
}

[Fact]
public void GivenDuplicateAlert_WhenIntake_ThenEnqueuesNothing()
{
    // Arrange
    _repository.TryAddOpen(Arg.Any<Incident>()).Returns(false);

    // Act
    _sut.Intake(new AlertBatchDto([Alert("a")]));

    // Assert
    _queue.DidNotReceive().Enqueue(Arg.Any<Guid>());
}

// same assertion (DidNotReceive) added to the resolved and invalid batch tests

// #region Arrange
private readonly IIncidentQueue _queue = Substitute.For<IIncidentQueue>();
// _sut = new AlertIntakeService(_repository, _validator, _clock, _queue);
```

**Implementation**
- `src/Core/AlertIntake.Application/Incidents/Services/IIncidentQueue.cs` (new)
  ```csharp
  public interface IIncidentQueue
  {
      void Enqueue(Guid incidentId);

      IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken);
  }
  ```
- `.../Incidents/Services/Implementations/InMemoryIncidentQueue.cs` (new): `[ExcludeFromCodeCoverage]`, a thin wrapper over an unbounded `Channel<Guid>` (part of .NET, no package). `TryWrite` never blocks the alert sender.
- `AlertIntakeService.cs` (modified): take `IIncidentQueue queue`; call `queue.Enqueue(incident.Id)` in the `TryAddOpen` success branch.
- `DependencyInjection.cs` (modified): `services.AddSingleton<IIncidentQueue, InMemoryIncidentQueue>();`

**Verify:** `dotnet test tests/AlertIntake.Application.UnitTests` and `dotnet build AlertIntake.slnx` green.

### Step 2: Workflow skeleton and background worker
**Goal:** sending an alert starts a MAF workflow with one step that only logs the incident id.

**Setup**
- `Directory.Packages.props`: new `Workflows` group with `Microsoft.Agents.AI.Workflows` `1.29.0` and `Microsoft.Extensions.Hosting.Abstractions` `10.0.15`.
- `AlertIntake.AnalysisWorkflow.csproj`: both packages, project reference to Application.
- New `tests/AlertIntake.AnalysisWorkflow.UnitTests` (NSubstitute, references the workflow project; plus `Microsoft.Extensions.DependencyInjection` in the Tests group for a real `ServiceCollection`), added with `dotnet sln AlertIntake.slnx add <path>`.
- `AlertIntake.Api.csproj`: reference the workflow project.

**Unit tests first** — `tests/AlertIntake.AnalysisWorkflow.UnitTests/IncidentProcessorTests.cs` (new)
```csharp
[Fact]
public async Task GivenIncidentId_WhenProcess_ThenRunsAnalysis()
{
    // Act
    await _sut.ProcessAsync(_incidentId, CancellationToken.None);

    // Assert
    await _runner.Received(1).RunAsync(_incidentId, CancellationToken.None);
}

[Fact]
public async Task GivenFailingRun_WhenProcess_ThenDoesNotThrow()
{
    // Arrange
    _runner.RunAsync(_incidentId, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));

    // Act
    var exception = await Record.ExceptionAsync(() => _sut.ProcessAsync(_incidentId, CancellationToken.None));

    // Assert
    exception.ShouldBeNull();
}

#region Arrange
private readonly Guid _incidentId = Guid.NewGuid();
private readonly IAnalysisRunner _runner = Substitute.For<IAnalysisRunner>();
private readonly IncidentProcessor _sut;

public IncidentProcessorTests()
{
    var provider = new ServiceCollection().AddSingleton(_runner).BuildServiceProvider();
    _sut = new IncidentProcessor(
        provider.GetRequiredService<IServiceScopeFactory>(),
        NullLogger<IncidentProcessor>.Instance);
}
#endregion
```

**Implementation** — `src/Workflows/AlertIntake.AnalysisWorkflow/`, folders per convention: `Analysis/Services/` (`IAnalysisRunner`), `Analysis/Services/Implementations/` (`AnalysisRunner`, `IncidentProcessor`), `Analysis/Executors/` (`EvidenceExecutor`), `Analysis/Workers/` (`AnalysisWorker`), `DependencyInjection.cs` in the root. Tests mirror this under `Analysis/`.
```csharp
public interface IAnalysisRunner
{
    Task RunAsync(Guid incidentId, CancellationToken cancellationToken);
}

public sealed class IncidentProcessor(IServiceScopeFactory scopes, ILogger<IncidentProcessor> logger)
{
    public async Task ProcessAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        try
        {
            var scope = scopes.CreateAsyncScope();
            await using (scope.ConfigureAwait(false))
            {
                // resolved inside the try: a configuration error must not stop the worker
                var runner = scope.ServiceProvider.GetRequiredService<IAnalysisRunner>();
                await runner.RunAsync(incidentId, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Analysis failed for incident {IncidentId}", incidentId);
        }
    }
}

public sealed class AnalysisWorker(IIncidentQueue queue, IncidentProcessor processor) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var incidentId in queue.DequeueAllAsync(stoppingToken).ConfigureAwait(false))
        {
            await processor.ProcessAsync(incidentId, stoppingToken).ConfigureAwait(false);
        }
    }
}

// check the MAF signatures against the installed package
public sealed class EvidenceExecutor(ILogger<EvidenceExecutor> logger) : Executor<Guid, Guid>("evidence")
{
    public override ValueTask<Guid> HandleAsync(Guid message, IWorkflowContext context, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Analysis started for incident {IncidentId}", message);
        return ValueTask.FromResult(message);
    }
}

public sealed class AnalysisRunner(EvidenceExecutor evidenceExecutor) : IAnalysisRunner
{
    public async Task RunAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        var workflow = new WorkflowBuilder(evidenceExecutor).WithOutputFrom(evidenceExecutor).Build();
        var run = await InProcessExecution.RunAsync(workflow, incidentId, cancellationToken: cancellationToken).ConfigureAwait(false);
        await using (run.ConfigureAwait(false))
        {
            // MAF reports executor failures as events, not as exceptions
            var failure = run.OutgoingEvents.OfType<WorkflowErrorEvent>().FirstOrDefault();
            if (failure is not null)
            {
                throw new InvalidOperationException("Analysis workflow failed.", failure.Exception);
            }
        }
    }
}
```
- `DependencyInjection.cs` (new): `AddAnalysisWorkflow()` registers `IncidentProcessor` (singleton), `EvidenceExecutor` and `IAnalysisRunner` (transient) and `AddHostedService<AnalysisWorker>()`.
- `src/Api/AlertIntake.Api/Program.cs` (modified): `builder.Services.AddAnalysisWorkflow();`

**Verify:** `dotnet test tests/AlertIntake.AnalysisWorkflow.UnitTests` and `dotnet test AlertIntake.slnx` green; run the API, send an alert, see "Analysis started for incident ..." in the log.

### Step 3: Evidence and "needs human" on the incident
**Goal:** an incident can carry evidence and a needs-human state; the repository can replace it atomically.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Incidents/LogEvidenceTests.cs` (new) and `IncidentTests.cs` (modified; remove `GivenNullLabels_...`, convention: no null checks; move the existing blank-fingerprint test from `ShouldThrow` to `Record.Exception`)
```csharp
[Fact]
public void GivenNoEntries_WhenCollected_ThenThrowsArgumentException()
{
    // Act
    var exception = Record.Exception(() => LogEvidence.Collected([], truncated: false, _now));

    // Assert
    exception.ShouldBeOfType<ArgumentException>();
}
// also: GivenEntries_WhenCollected_..., GivenNothingFound_WhenNoLogsFound_...,
// GivenReason_WhenNotCollectable_...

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
    incident.Status.ShouldBe(IncidentStatus.Open);
}
// also: GivenOpenIncident_WhenWithEvidence_...
```

**Implementation** — `src/Core/AlertIntake.Application/Incidents/`
- `Enums/EvidenceStatus.cs` (new): `Collected`, `NoLogsFound`, `NotCollectable`.
- `EvidenceEntry.cs` (new): `public sealed record EvidenceEntry(DateTimeOffset Timestamp, string Level, string Message);`
- `LogEvidence.cs` (new): private constructor; `Status`, `Entries`, `Truncated`, `Reason`, `CollectedAt`; factories `Collected(entries, truncated, at)` (entries not empty), `NoLogsFound(at)`, `NotCollectable(reason, at)`.
- `Incident.cs` (modified): `LogEvidence? Evidence`, `string? NeedsHumanReason`, `WithEvidence(evidence)`, `MarkNeedsHuman(reason)`, both returning a new instance; remove the `ThrowIfNull` guards.
- `IncidentStatus.cs` (modified): add `NeedsHuman`.
- `IncidentErrors.cs` (modified): add `ConcurrentUpdateCode = "incidents.concurrent_update"`.
- `IIncidentRepository.cs` (modified):
  ```csharp
  /// <summary>Replaces <paramref name="current"/> with <paramref name="updated"/>; false if the stored instance changed. Atomic.</summary>
  bool TryReplace(Incident current, Incident updated);
  ```
- `InMemoryIncidentRepository.cs`: `_openByFingerprint.TryUpdate(current.Fingerprint, updated, current)`.

A `NeedsHuman` incident stays in the store, so the same fingerprint remains a duplicate. Update the "open incident" XML comment on `TryAddOpen` to say so.

**Verify:** `dotnet test tests/AlertIntake.Application.UnitTests` green.

### Step 4: Evidence collector
**Goal:** all evidence rules for one incident, without the workflow.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Incidents/EvidenceCollectorTests.cs` (new); substitutes `IIncidentRepository`, `ILogRetrievalService`, `TimeProvider`
```csharp
[Fact]
public async Task GivenLogSourceError_WhenCollect_ThenMarksNeedsHuman()
{
    // Arrange
    _logs.GetAsync(Arg.Any<GetLogsDto>(), Arg.Any<CancellationToken>())
        .Returns(new ErrorDto(LogErrors.SourceUnavailableCode, "Seq returned 503.", NoDetails));

    // Act
    var result = await _sut.CollectAsync(_incident.Id, CancellationToken.None);

    // Assert
    result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
    result.AsT0.NeedsHumanReason.ShouldBe("Seq returned 503.");
    await _logs.Received(1).GetAsync(Arg.Any<GetLogsDto>(), Arg.Any<CancellationToken>());
}
```
Other tests:
- `GivenLogsFound_WhenCollect_ThenSavesCollectedEvidenceWithTruncatedFlag`
- `GivenNoLogs_WhenCollect_ThenSavesNoLogsFoundEvidence`
- `GivenNoServiceLabel_WhenCollect_ThenNotCollectableAndLogsNotRequested`
- `GivenRejectedLabel_WhenCollect_ThenNotCollectableWithValidationMessage`
- `GivenServiceAndEnvironment_WhenCollect_ThenRequestsOnlyThoseAndStartsAt`
- `GivenUnknownIncident_WhenCollect_ThenNotFoundError`
- `GivenIncidentChangedConcurrently_WhenCollect_ThenConcurrentUpdateError`

**Implementation** — `Incidents/Services/IEvidenceCollector.cs`, `Services/Implementations/EvidenceCollector.cs`, `Incidents/Mappers/IncidentsMappingExtensions.cs` (`LogEntryDto → EvidenceEntry`)
```csharp
public async Task<OneOf<Incident, ErrorDto>> CollectAsync(Guid incidentId, CancellationToken cancellationToken)
{
    var incident = repository.GetById(incidentId);
    if (incident is null)
    {
        return NotFound();
    }

    if (!incident.Labels.TryGetValue("service", out var service) || string.IsNullOrWhiteSpace(service))
    {
        return Save(incident, incident.WithEvidence(LogEvidence.NotCollectable("Label 'service' is missing.", clock.GetUtcNow())));
    }

    var environment = incident.Labels.GetValueOrDefault("environment");
    var outcome = await logRetrievalService.GetAsync(new GetLogsDto(service, environment, incident.StartsAt), cancellationToken).ConfigureAwait(false);
    if (outcome.TryPickT1(out var error, out var found))
    {
        var invalidRequest = string.Equals(error.Code, LogErrors.InvalidRequestCode, StringComparison.Ordinal);
        return Save(incident, invalidRequest
            ? incident.WithEvidence(LogEvidence.NotCollectable(string.Join(' ', error.Details.SelectMany(d => d.Value)), clock.GetUtcNow()))
            : incident.MarkNeedsHuman(error.Message));
    }

    var evidence = found.Entries.Count == 0
        ? LogEvidence.NoLogsFound(clock.GetUtcNow())
        : LogEvidence.Collected(found.Entries.ToEvidenceEntries(), found.Truncated, clock.GetUtcNow());
    return Save(incident, incident.WithEvidence(evidence));
}
```
`Save` returns `updated` if `TryReplace` succeeds, otherwise the concurrent update error. Register `IEvidenceCollector` as **transient** (it depends on the transient, `HttpClient`-backed log retrieval).

**Verify:** `dotnet test tests/AlertIntake.Application.UnitTests --filter "FullyQualifiedName~EvidenceCollectorTests"` green.

### Step 5: Evidence in the workflow
**Goal:** the workflow step really collects logs; a crashed run marks the incident as needing a human.

**Unit tests first** — workflow test project
- `AnalysisRunnerTests` (new; runs the real in-process workflow with a substituted `IEvidenceCollector`):
  - `GivenIncident_WhenRun_ThenCollectsEvidence`
  - `GivenCollectorThrows_WhenRun_ThenThrows`
  - `GivenCollectorError_WhenRun_ThenThrows`
- `IncidentProcessorTests` (modified; adds a substituted `IIncidentRepository`):
  ```csharp
  [Fact]
  public async Task GivenFailingRun_WhenProcess_ThenMarksNeedsHumanWithoutExceptionText()
  {
      // Arrange
      _runner.RunAsync(_incident.Id, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("password=1"));

      // Act
      await _sut.ProcessAsync(_incident.Id, CancellationToken.None);

      // Assert
      _repository.Received(1).TryReplace(_incident,
          Arg.Is<Incident>(i => i.Status == IncidentStatus.NeedsHuman && i.NeedsHumanReason == "Analysis workflow failed."));
  }
  ```

**Implementation**
- `EvidenceExecutor.cs` (modified): depends on `IEvidenceCollector`; on an error result throws `InvalidOperationException(error.Code)`.
- `IncidentProcessor.cs` (modified): in the `catch`, `GetById` + `TryReplace(incident, incident.MarkNeedsHuman("Analysis workflow failed."))`.

**Integration test** — `tests/AlertIntake.Api.IntegrationTests/`
- `AlertIntakeApiFactory.cs` (new): `WebApplicationFactory<Program>` that replaces `ILogSource` with a private `FakeLogSource` returning one entry, so tests never call Seq.
- Existing endpoint tests use this factory.
- `GivenNewAlertWithService_WhenProcessed_ThenIncidentHasEvidence`: post the alert, poll the repository with a timeout until `Evidence` is set.

**Verify:** `dotnet test AlertIntake.slnx` green.

### Step 6: Evidence in the single-alert API answer
**Goal:** `GET /alerts/{id}` returns evidence and the needs-human reason; the list is unchanged.

**Tests first** — `tests/AlertIntake.Api.IntegrationTests/AlertQueryEndpointTests.cs` (modified)
- `GivenProcessedAlert_WhenGetById_ThenReturnsEvidence`
- `GivenLogSourceFailure_WhenGetById_ThenReturnsNeedsHumanReason` (fake source returns `logs.source_unavailable` for a chosen service name)

**Implementation**
- Application: `Incidents/DTOs/LogEvidenceDto.cs` (new: status, reason, `IReadOnlyList<LogEntryDto>`, truncated, collected at); `IncidentDto` gets `LogEvidenceDto? Evidence` and `string? NeedsHumanReason`; `ToDto` maps both.
- API: `Incidents/DTOs/IncidentDetailsResponseDto.cs` and `LogEvidenceResponseDto.cs` (new, entries reuse `LogEntryResponseDto`); mapper `ToDetailsResponse()`; `GET /alerts/{id}` uses it. `evidence: null` means not collected yet. A provider failure is part of the `200` body, never a `503`.

**Verify:** `dotnet test tests/AlertIntake.Api.IntegrationTests` green.

### Step 7: Evidence in the Alerts tab
**Goal:** the details panel shows the logs, or why there are none.

**Unit tests first** — `tests/AlertIntake.Ui.UnitTests/Alerts/AlertsMappingExtensionsTests.cs` (modified)
```csharp
[Fact]
public void GivenNoEvidenceAndOpen_WhenToEvidenceView_ThenNotCollectedYet()
{
    // Arrange
    var details = CreateDetails(evidence: null);

    // Act
    var view = details.ToEvidenceView();

    // Assert
    view.State.ShouldBe(EvidenceViewState.NotCollectedYet);
}
```
Plus one test each for `NeedsHuman`, `Collected`, `NoLogsFound`, `NotCollectable`.

**Implementation** — `src/Ui/AlertIntake.Ui/`
- `Alerts/DTOs/AlertDetailsDto.cs`, `LogEvidenceDto.cs`, `LogEntryDto.cs`, `EvidenceViewDto.cs`; `Alerts/Enums/EvidenceViewState.cs` (new).
- `AlertsMappingExtensions.ToEvidenceView()` (modified).
- `IAlertClient.GetByIdAsync` returns `OneOf<AlertDetailsDto, ErrorDto>`.
- `Components/Pages/Alerts.razor`: "Evidence" section. Logs rendered with `@` only (encoded), never as `MarkupString`; show "truncated" when set.

**Verify:** `dotnet test tests/AlertIntake.Ui.UnitTests` green; run API, UI and Seq, send an alert from Testing workflow, open its details and press Refresh.

## Success criteria coverage

| Success criterion | Covered by |
|---|---|
| Workflow starts exactly once; not for duplicates or resolved | Step 1 / intake enqueue tests |
| Sender acknowledged without waiting | Step 1 (non-blocking enqueue) + Step 2 (background worker) |
| A failed run does not stop later incidents | Step 2 / `GivenFailingRun_WhenProcess_ThenDoesNotThrow` |
| Only service, environment and start time reach the query | Step 4 / `GivenServiceAndEnvironment_WhenCollect_...` |
| Logs saved, with the "cut" information | Step 4 / `GivenLogsFound_WhenCollect_...` |
| No logs → saved and marked | Step 4 / `GivenNoLogs_WhenCollect_...` |
| No usable service label → not collectable, provider not queried | Step 4 / two not-collectable tests |
| Provider error → no retry, needs human | Step 4 / `GivenLogSourceError_WhenCollect_...` |
| API returns evidence, status and reason | Step 6 integration tests |
| Alerts tab shows the same, plain text, "not collected yet" | Step 7 mapping tests + manual check |

## Risks and mitigations
- MAF package may require newer `Microsoft.Extensions.*` versions or emit warnings → align patch versions; fix warnings, ask before suppressing anything.
- MAF signatures and `WorkflowErrorEvent` behaviour were checked against 1.29.0 in step 2; `GivenCollectorThrows_WhenRun_ThenThrows` (step 5) guards it.
- Integration tests run the real worker → fake log source from step 5.
- One worker processes incidents one by one, so a slow log source delays the rest → acceptable now; the log client has a timeout.
- Queue and store are in memory → pending work is lost on restart (accepted).

## Out of this plan
- README update (the user will do it, per business decisions).
- `test-execution` needs a script for the new test project.

## Open questions
- Which property real applications use for the service name. Not blocking: it is configurable (`Seq:ServiceProperty`, default `service`).
