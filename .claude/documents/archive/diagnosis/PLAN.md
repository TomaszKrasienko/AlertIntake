# Diagnosis: implementation plan

## Overview
- **Goal:** after the evidence step, a model reads the redacted alert and logs and the incident gets a short probable cause and one of the statuses `Diagnosed`, `NeedsSourceCode`, `NeedsHuman`.
- **Readiness today:** Partial. Workflow, worker, immutable `Incident`, redactor and the adapter pattern (`ILogSource`/`SeqLogSource`) exist. No diagnosis, no model port, no model adapter.
- **Approach:**
  - All AI code lives in `AlertIntake.AnalysisWorkflow` (convention): prompt, reply parsing, status rules, the transport-only port `ILanguageModel` and its adapter. Application keeps only the incident state.
  - One adapter for any OpenAI-compatible `chat/completions` API (plain typed `HttpClient`, no new package). OpenCode Zen is only configuration; another OpenAI-compatible provider is a config change, another protocol is a new adapter.
  - `DiagnosisExecutor` is a thin second MAF step; skip rules live in `DiagnosisService`.
  - Tools, source code and MAF `ChatClientAgent` / `IChatClient` are left to the code-fix feature.

## Architecture

```mermaid
flowchart LR
    subgraph Wf [AnalysisWorkflow]
        W[AnalysisWorker] --> R[AnalysisRunner]
        R --> E[EvidenceExecutor] --> D[DiagnosisExecutor]
        D --> DS[DiagnosisService]
        DS --> PF[DiagnosisPromptFactory]
        DS --> P[[ILanguageModel]]
        A[OpenAiCompatibleModel] -. implements .-> P
    end
    subgraph App [Application]
        RED[LogRedactor]
        REPO[(IIncidentRepository)]
    end
    PF --> RED
    DS --> REPO
    A -- POST chat/completions --> Z[(OpenCode Zen)]
```

## Steps

### Step 1: Statuses and diagnosis on the incident
**Goal:** an incident can carry a diagnosis text and reach the two new statuses; the text survives every later change.

**Unit tests first** — `tests/AlertIntake.Application.UnitTests/Incidents/IncidentTests.cs` (modified)
```csharp
[Fact]
public void GivenDiagnosedText_WhenMarkDiagnosed_ThenStatusDiagnosedWithText()
{
    // Act
    var updated = CreateIncident().WithDiagnosis("Database pool exhausted.").MarkDiagnosed();

    // Assert
    updated.Status.ShouldBe(IncidentStatus.Diagnosed);
    updated.Diagnosis.ShouldBe("Database pool exhausted.");
}

[Fact]
public void GivenDiagnosedText_WhenMarkNeedsSourceCode_ThenStatusNeedsSourceCodeWithText() { ... }

[Fact]
public void GivenDiagnosedText_WhenMarkNeedsHuman_ThenKeepsDiagnosis() { ... }
```

**Implementation**
- `Incidents/IncidentStatus.cs` (modified): add `Diagnosed`, `NeedsSourceCode`.
- `Incidents/Incident.cs` (modified): add `string? Diagnosis`; one private copy method so no field is dropped.
  ```csharp
  public Incident WithEvidence(LogEvidence evidence) => With(Status, evidence, NeedsHumanReason, Diagnosis);
  public Incident WithDiagnosis(string diagnosis) => With(Status, Evidence, NeedsHumanReason, diagnosis);
  public Incident MarkDiagnosed() => With(IncidentStatus.Diagnosed, Evidence, NeedsHumanReason, Diagnosis);
  public Incident MarkNeedsSourceCode() => With(IncidentStatus.NeedsSourceCode, Evidence, NeedsHumanReason, Diagnosis);
  public Incident MarkNeedsHuman(string reason) => With(IncidentStatus.NeedsHuman, Evidence, reason, Diagnosis);
  ```
- `Incidents/IIncidentRepository.cs` (modified): fix the comment that says an incident is "open or waiting for a human" (any stored status blocks a duplicate).

**Verify:** `dotnet test tests/AlertIntake.Application.UnitTests --filter "FullyQualifiedName~IncidentTests"` green.

### Step 2: Redacted prompt
**Goal:** a prompt built from the incident in which alert content and logs are redacted and bounded.

**Unit tests first**
- `tests/AlertIntake.Application.UnitTests/Logs/LogRedactorTests.cs` (modified): `GivenUrlWithCredentials_WhenRedactText_ThenPasswordReplaced`.
- `tests/AlertIntake.AnalysisWorkflow.UnitTests/Diagnoses/DiagnosisPromptFactoryTests.cs` (new, real `LogRedactor`):
```csharp
[Fact]
public void GivenSecretInAnnotation_WhenCreate_ThenPromptContainsRedactionMarker() { ... }

[Fact]
public void GivenSecretNamedLabel_WhenCreate_ThenValueRedacted() { ... }   // label password=hunter2

[Fact]
public void GivenCollectedLogs_WhenCreate_ThenPromptContainsLogLines() { ... }

[Fact]
public void GivenHugeAnnotation_WhenCreate_ThenAlertSectionIsCut() { ... }

[Fact]
public void GivenGeneratorUrl_WhenCreate_ThenItIsNotSent() { ... }
```

**Implementation**
- `src/Workflows/AlertIntake.AnalysisWorkflow/Diagnoses/Prompts/diagnosis.md` (new): the model instructions (untrusted `<alert>`/`<logs>`, JSON with `outcome` and `cause`); never hardcoded in C#. Copied to the output by the `.csproj`.
- `Diagnoses/Services/IDiagnosisInstructionsProvider.cs` and `Services/Implementations/DiagnosisInstructionsProvider.cs` (new): reads the file from `Diagnosis:InstructionsPath` once, injected with `IOptions<DiagnosisOptions>`; the prompt factory takes the provider.
- `Diagnoses/DiagnosisOptions.cs` (record, `required InstructionsPath`) and `Diagnoses/Validators/DiagnosisOptionsValidator.cs`: a missing setting or file stops the start.
- Tests: `DiagnosisInstructionsProviderTests`, `DiagnosisOptionsValidatorTests`, `GivenInstructions_WhenCreate_ThenPromptCarriesThem`.
- `Logs/Services/Implementations/LogRedactor.cs` (modified): the private `Redact(string)` becomes `public string RedactText(string text)`; add a pattern for `scheme://user:password@host`.
- `src/Workflows/AlertIntake.AnalysisWorkflow/Diagnoses/DTOs/ModelPromptDto.cs` (new): `record ModelPromptDto(string Instructions, string Input)`.
- `Diagnoses/Services/Implementations/DiagnosisPromptFactory.cs` (new):
  ```csharp
  public sealed class DiagnosisPromptFactory(LogRedactor redactor, IDiagnosisInstructionsProvider instructionsProvider)
  {
      private const int MaxAlertLength = 4000;

      public ModelPromptDto Create(Incident incident) { ... }
      // alert: labels then annotations, ordered by key, each "key=value" line redacted, block cut to MaxAlertLength
      // logs: "timestamp level message" per evidence entry (already redacted by log retrieval)
  }
  ```

**Verify:** `dotnet test --filter "FullyQualifiedName~DiagnosisPromptFactoryTests|FullyQualifiedName~LogRedactorTests"` green.

### Step 3: Model port and reply parsing
**Goal:** the provider-agnostic port, and a strict mapping of the model's text to a diagnosis.

**Unit tests first** — `tests/AlertIntake.AnalysisWorkflow.UnitTests/Diagnoses/DiagnosisMappingExtensionsTests.cs` (new). Replies are built by serializing a private record, not from raw JSON strings.
```csharp
[Theory]
[InlineData("Diagnosed", DiagnosisOutcome.Diagnosed)]
[InlineData("NeedsSourceCode", DiagnosisOutcome.NeedsSourceCode)]
[InlineData("needshuman", DiagnosisOutcome.NeedsHuman)]
public void GivenKnownOutcome_WhenToDiagnosis_ThenDiagnosis(string outcome, DiagnosisOutcome expected) { ... }

[Theory]
[InlineData("Open")]
[InlineData("1")]
[InlineData("")]
public void GivenUnknownOutcome_WhenToDiagnosis_ThenUnreadableError(string outcome) { ... }

[Fact] public void GivenFencedReply_WhenToDiagnosis_ThenDiagnosis() { ... }
[Theory] public void GivenPlainText_WhenToDiagnosis_ThenUnreadableError() { ... }
[Fact] public void GivenBlankCause_WhenToDiagnosis_ThenUnreadableError() { ... }
[Fact] public void GivenLongCause_WhenToDiagnosis_ThenCutToLimit() { ... }
```

**Implementation** (all new, under `src/Workflows/AlertIntake.AnalysisWorkflow/Diagnoses/`)
- `Enums/DiagnosisOutcome.cs`: `Diagnosed`, `NeedsSourceCode`, `NeedsHuman`.
- `DTOs/ModelReplyDto.cs`: `record ModelReplyDto(string Text)`; `DTOs/DiagnosisDto.cs`: `record DiagnosisDto(DiagnosisOutcome Outcome, string Cause)`; `DTOs/DiagnosisAnswerDto.cs`: `record DiagnosisAnswerDto(string? Outcome, string? Cause)`.
- `DiagnosisErrors.cs`: `ModelUnavailableCode = "diagnoses.model_unavailable"`, `UnreadableAnswerCode = "diagnoses.unreadable_answer"`.
- `Services/ILanguageModel.cs`:
  ```csharp
  /// <summary>Text-in, text-out model provider without tools. Failures carry DiagnosisErrors.ModelUnavailableCode.</summary>
  public interface ILanguageModel
  {
      Task<OneOf<ModelReplyDto, ErrorDto>> CompleteAsync(ModelPromptDto prompt, CancellationToken cancellationToken);
  }
  ```
- `Mappers/DiagnosisMappingExtensions.cs`: `ToDiagnosis(this ModelReplyDto)` returns `OneOf<DiagnosisDto, ErrorDto>`. Takes the text from the first `{` to the last `}`, deserializes with `JsonSerializerOptions.Web`, catches `JsonException`, matches the outcome by name only, cuts the cause to 2000 characters.

**Verify:** `dotnet test tests/AlertIntake.AnalysisWorkflow.UnitTests --filter "FullyQualifiedName~DiagnosisMappingExtensionsTests"` green.

### Step 4: OpenAI-compatible adapter (OpenCode Zen)
**Goal:** a working `ILanguageModel` configured from the `Model` section.

**Unit tests first** — `tests/AlertIntake.AnalysisWorkflow.UnitTests/Models/OpenAiCompatibleMappingExtensionsTests.cs` (new). The HTTP client itself is not unit tested (convention).
```csharp
[Fact]
public void GivenPrompt_WhenToChatRequest_ThenSystemAndUserMessagesWithModelName() { ... }

[Fact]
public void GivenResponseWithContent_WhenToModelReply_ThenReplyText() { ... }

[Theory]  // no choices, no message, blank content
public void GivenEmptyResponse_WhenToModelReply_ThenModelUnavailableError(...) { ... }
```

**Implementation**
- `src/Workflows/AlertIntake.AnalysisWorkflow/Models/OpenAiCompatible/` (new): `OpenAiCompatibleModel.cs`, `ModelOptions.cs`, `DTOs/{ChatCompletionRequestDto,ChatCompletionResponseDto,ChatChoiceDto,ChatMessageDto}.cs`, `Mappers/OpenAiCompatibleMappingExtensions.cs`.
  ```csharp
  public sealed record ModelOptions
  {
      public const string SectionName = "Model";
      public required string BaseUrl { get; init; }
      public required string Name { get; init; }
      /// <summary>User secrets or environment variables only, never appsettings.</summary>
      public string? ApiKey { get; init; }
      public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(60);
  }
  ```
  `OpenAiCompatibleModel` posts to `chat/completions` and maps non-success status, `HttpRequestException`, `JsonException` and timeout to `ModelUnavailableCode`, like `SeqLogSource`. Error messages contain no URL, key or response body.
- `src/Workflows/AlertIntake.AnalysisWorkflow/DependencyInjection.cs` (modified): `AddAnalysisWorkflow(configuration)` registers `AddHttpClient<ILanguageModel, OpenAiCompatibleModel>` with base address, timeout, response size cap and `Authorization: Bearer` when a key is set; `Program.cs` passes the configuration.
- `src/Workflows/AlertIntake.AnalysisWorkflow/AlertIntake.AnalysisWorkflow.csproj` (modified): `Microsoft.Extensions.Http`, `Microsoft.Extensions.Options.ConfigurationExtensions`.
- `src/Api/AlertIntake.Api/appsettings.json` (modified):
  ```json
  "Model": { "BaseUrl": "https://opencode.ai/inference/openai/v1/", "Name": "glm-5.3-flash", "Timeout": "00:01:00" }
  ```
- `AlertIntake.Api.csproj` (modified): add `UserSecretsId` (`dotnet user-secrets init`); the key is set as `Model:ApiKey` or `Model__ApiKey`.
- Before writing the adapter, confirm the base URL and model id against https://opencode.ai/docs/zen/ (the gateway paths have changed over time).

**Verify:** `dotnet test tests/AlertIntake.AnalysisWorkflow.UnitTests` and `dotnet build AlertIntake.slnx` green.

**Options (added during implementation):** `LogOptions`, `SeqOptions`, `ModelOptions` and `DiagnosisOptions` are immutable records validated at startup (`ValidateWithFluentValidation`, `<Area>/Validators/`).

### Step 5: Diagnosis service
**Goal:** the rules that decide whether the model is called and which status the incident gets.

**Unit tests first** — `tests/AlertIntake.AnalysisWorkflow.UnitTests/Diagnoses/DiagnosisServiceTests.cs` (new; substitutes `ILanguageModel` and `IIncidentRepository`, real prompt factory)
```csharp
[Theory]  // Diagnosed -> Diagnosed, NeedsSourceCode -> NeedsSourceCode
public async Task GivenModelAnswer_WhenDiagnose_ThenSavesStatusAndCause(...) { ... }

[Fact] public async Task GivenModelNeedsHuman_WhenDiagnose_ThenNeedsHumanWithCauseAndReason() { ... }
[Fact] public async Task GivenNoLogsFound_WhenDiagnose_ThenNeedsHumanAndModelNotCalled() { ... }
[Fact] public async Task GivenNotCollectableLogs_WhenDiagnose_ThenNeedsHumanAndModelNotCalled() { ... }
[Fact] public async Task GivenNeedsHumanIncident_WhenDiagnose_ThenUnchangedAndModelNotCalled() { ... }
[Fact] public async Task GivenAlreadyDiagnosed_WhenDiagnose_ThenModelNotCalled() { ... }
[Fact] public async Task GivenModelError_WhenDiagnose_ThenNeedsHumanWithReasonAndOneCall() { ... }
[Fact] public async Task GivenUnreadableAnswer_WhenDiagnose_ThenNeedsHumanWithReason() { ... }
[Fact] public async Task GivenUnknownIncident_WhenDiagnose_ThenNotFoundError() { ... }
[Fact] public async Task GivenChangedIncident_WhenDiagnose_ThenConcurrentUpdateError() { ... }
```

**Implementation**
- `src/Workflows/AlertIntake.AnalysisWorkflow/Diagnoses/Services/IDiagnosisService.cs` (new) and `Services/Implementations/DiagnosisService.cs` (new):
  ```csharp
  public async Task<OneOf<Incident, ErrorDto>> DiagnoseAsync(Guid incidentId, CancellationToken cancellationToken)
  {
      // not found -> error
      // Status != Open -> return as is (already handled)
      // Evidence is null or not Collected -> Save(MarkNeedsHuman(reason)); no model call
      // model error or unreadable answer -> Save(MarkNeedsHuman(error.Message)); no retry
      // else WithDiagnosis(cause), then MarkDiagnosed / MarkNeedsSourceCode /
      //      MarkNeedsHuman("The model could not determine the cause.")
  }
  ```
  Model failures are saved on the incident and returned as a success, so the worker does not replace the reason with the generic one.
- `src/Workflows/AlertIntake.AnalysisWorkflow/DependencyInjection.cs` (modified): `AddTransient<IDiagnosisService, DiagnosisService>()`.

**Verify:** `dotnet test tests/AlertIntake.AnalysisWorkflow.UnitTests` green.

### Step 6: Diagnosis in the workflow
**Goal:** every new incident goes evidence → diagnosis; tests never call a real model.

**Tests first**
- `tests/AlertIntake.AnalysisWorkflow.UnitTests/Analysis/AnalysisRunnerTests.cs` (modified): `GivenIncident_WhenRun_ThenDiagnosesAfterEvidence` (`Received.InOrder`), `GivenDiagnosisError_WhenRun_ThenThrows`, `GivenCollectorError_WhenRun_ThenDoesNotDiagnose`.
- `tests/AlertIntake.Api.IntegrationTests/AlertIntakeApiFactory.cs` (modified): replace `ILanguageModel` with `FakeLanguageModel` (answers `Diagnosed`; fails for service `model-failure`).
- `tests/AlertIntake.Api.IntegrationTests/DiagnosisProcessingTests.cs` (new): `GivenNewAlert_WhenProcessed_ThenIncidentIsDiagnosed`, `GivenModelFailure_WhenProcessed_ThenNeedsHumanWithReason`.
- `tests/AlertIntake.Api.IntegrationTests/AlertQueryEndpointTests.cs` (**existing tests changed**): processed means status is no longer `Open`; expected status becomes `Diagnosed`. `GivenSavedAlert_WhenGetById_ThenReturnsAllData` waits for processing instead of asserting `Open` (it would race with the worker).

**Implementation**
- `Analysis/Executors/DiagnosisExecutor.cs` (new): `DiagnosisExecutor(IDiagnosisService diagnosisService, ILogger<DiagnosisExecutor> logger) : Executor<Guid, Guid>("diagnosis")`; throws on `ErrorDto`, logs the status only.
- `Analysis/Services/Implementations/AnalysisRunner.cs` (modified):
  ```csharp
  var workflow = new WorkflowBuilder(evidenceExecutor)
      .AddEdge(evidenceExecutor, diagnosisExecutor)
      .WithOutputFrom(diagnosisExecutor)
      .Build();
  ```
- `DependencyInjection.cs` (modified): `AddTransient<DiagnosisExecutor>()`.

**Verify:** `dotnet test AlertIntake.slnx` green.

### Step 7: Diagnosis in the API and the Alerts tab
**Goal:** alert details show the status, the diagnosis text and the NeedsHuman reason.

**Tests first**
- `AlertQueryEndpointTests.cs` (modified): `GivenProcessedAlert_WhenGetById_ThenReturnsDiagnosis`.
- `tests/AlertIntake.Ui.UnitTests/Alerts/AlertsMappingExtensionsTests.cs` (modified): `GivenDiagnosis_WhenToDiagnosisText_ThenDiagnosis`, `GivenOpenWithoutDiagnosis_WhenToDiagnosisText_ThenNotDiagnosedYet`, `GivenNeedsHumanWithoutDiagnosis_WhenToDiagnosisText_ThenNoDiagnosis`; `CreateDetails` gets the new argument.

**Implementation**
- `IncidentDto`, `IncidentDetailsResponseDto`, `AlertDetailsDto` (modified): add `string? Diagnosis`; both `IncidentsMappingExtensions` copy it. The list response is unchanged.
- `Alerts/Mappers/AlertsMappingExtensions.cs` (modified): `ToDiagnosisText(this AlertDetailsDto)`.
- `Components/Pages/Alerts.razor` (modified): a "Diagnosis" section above "Evidence", rendered as plain text. The existing Evidence section already shows the NeedsHuman reason together with the logs.

**Verify:** `dotnet test AlertIntake.slnx` green; manually: run Seq, API (with `Model:ApiKey`) and UI, send a test alert, check the diagnosis in the Alerts tab.

### Step 8: Update README.md and as-is docs
**Goal:** docs match the design.
- `README.md`: status line; workflow component (evidence → diagnosis, the three statuses); `Model` configuration and the API key; note that redacted alert content and logs are sent to an external provider.
- `documentation/`: run `/flow-docs`.

**Verify:** review the diff.

## Success criteria coverage

| Success criterion | Covered by (step / test) |
|-------------------|--------------------------|
| Diagnosed exactly once | 5 / `GivenAlreadyDiagnosed_...`; 6 / `GivenNewAlert_...` |
| Cause text and one of three statuses | 3 / outcome tests; 5 / `GivenModelAnswer_...` |
| No or uncollectable logs → NeedsHuman, no call | 5 / `GivenNoLogsFound_...`, `GivenNotCollectableLogs_...` |
| Already NeedsHuman → no call | 5 / `GivenNeedsHumanIncident_...` |
| Model error or unreadable answer → no retry, NeedsHuman | 5 / `GivenModelError_...`, `GivenUnreadableAnswer_...`; 6 / `GivenModelFailure_...` |
| Redacted before sending | 2 / prompt factory and redactor tests |
| Alert or log text cannot set anything else | 3 / `GivenUnknownOutcome_...`; no tools in the port |
| Failed diagnosis does not stop later incidents | existing `IncidentProcessorTests`; adapter timeout (step 4) |
| Provider replaceable | design: `ILanguageModel`; steps 5 and 6 run without the adapter |
| Visible in API and UI | 7 tests |

## Risks and mitigations
- Redaction misses a secret and it leaves the system → redact every alert line, send only labels, annotations and evidence; add patterns as findings appear.
- Model provider keeps or trains on data → default is a paid model; check its data policy before real data. Free Zen models are stated to work only inside OpenCode.
- A slow model delays the following incidents (processed one at a time) → 60 s timeout.
- Cost during an alert storm (no rate limit) → accepted for now.
- Missing API key → the call fails and incidents become NeedsHuman with the HTTP status; evidence is still collected.
- A wrong `Model`, `Seq`, `Logs` or `Diagnosis` setting → the options validators stop the start.

## Open questions
- `glm-5.3-flash` as the default model is a proposal (cheap, `chat/completions`); its data policy still needs checking.
- README still describes leases and 3 attempts for the worker (rejected earlier); fix in step 8 or leave to the user.
