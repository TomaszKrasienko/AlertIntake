# pr-6-review: implementation plan

## Overview
- **Goal:** Bring PR #6 (`feature/diagnosis`) in line with its 14 review threads and the new conventions, across all files changed in the PR, without behavior changes.
- **Readiness today:** Ready. All code and tests exist; the work is mechanical (renames, reordering, constants, 4-6 new tests, 3 removed) plus one structural change (`LogOptions` to Infrastructure behind an Application abstraction).
- **Approach:**
  - One `ValidateAndConfigure` extension (bind section + register `IValidator<T>` + validate on start) replaces `ValidateWithFluentValidation` and the manual validator registrations.
  - `ValidateAndConfigure` is an `IServiceCollection` extension that returns `IServiceCollection`.
  - `LogOptions`, its validator and registration move to Infrastructure; Application defines `ILogLimitsConfigurationProvider` (one method per limit) and Infrastructure implements it.
  - Test classes are refactored per class to the new `testing.md` rules; src magic strings become `const string`.
  - Each step leaves `dotnet build` and `dotnet test` green.

## Architecture

```mermaid
flowchart LR
    subgraph Application
        LL[ILogLimitsConfigurationProvider]
        LT[LogTrimmer / LogRetrievalService]
        VC["ValidateAndConfigure (Common)"]
    end
    subgraph Infrastructure
        LO[LogOptions]
        LV[LogOptionsValidator]
        DI[AddInfrastructure]
        LP[LogLimitsConfigurationProvider]
    end
    CFG[(Logs section)] --> DI
    DI -->|ValidateAndConfigure| VC
    DI -->|registers| LP
    LP -.->|implements| LL
    LP -->|reads| LO
    LV --> LO
    LT -->|reads| LL
```

## Steps

### Step 1: `ValidateAndConfigure` extension and options registrations
**Goal:** One `IServiceCollection` extension binds the section, registers the validator and validates on start, and returns `IServiceCollection`; Seq, Diagnosis and Model registrations use it. Covers thread 1.

**Unit tests first:** none. `FluentOptionsValidatorTests` only checks the plumbing set up by `OptionsBuilderExtensions` (a substituted validator behind an adapter), which is registration, not business logic (`testing.md`: no DI tests). The test class is deleted in this step; start-up validation is exercised by the API integration tests and by each options validator's own tests.

**Implementation**
- `tests/AlertIntake.Application.UnitTests/Common/FluentOptionsValidatorTests.cs` (deleted).
- Everything that validates and injects configuration lives in Infrastructure: `src/Infrastructure/AlertIntake.Infrastructure/Common/ServiceCollectionOptionsExtensions.cs` (new, namespace `AlertIntake.Infrastructure.Common`; replaces `Application/Common/OptionsBuilderExtensions.cs`, deleted) and `Common/Validators/FluentOptionsValidator.cs` (moved from Application). Application gets no Configuration package.
- `src/Workflows/AlertIntake.AnalysisWorkflow/AlertIntake.AnalysisWorkflow.csproj` (modified): add a `ProjectReference` to Infrastructure.
```csharp
public static class ServiceCollectionOptionsExtensions
{
    /// <summary>
    /// Binds the configuration section to the options, registers their FluentValidation validator
    /// and stops the start when the options do not pass it.
    /// </summary>
    public static IServiceCollection ValidateAndConfigure<TOptions, TValidator>(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName)
        where TOptions : class
        where TValidator : class, IValidator<TOptions>
    {
        services.TryAddSingleton<IValidator<TOptions>, TValidator>();
        services.TryAddSingleton<IValidateOptions<TOptions>, FluentOptionsValidator<TOptions>>();
        services.AddOptions<TOptions>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateOnStart();
        return services;
    }
}
```
- `src/Infrastructure/AlertIntake.Infrastructure/DependencyInjection.cs` (modified): replace the validator line and the `AddOptions<SeqOptions>()...` chain with `services.ValidateAndConfigure<SeqOptions, SeqOptionsValidator>(configuration, SeqOptions.SectionName);` (add `using AlertIntake.Infrastructure.Common;`).
- `src/Workflows/AlertIntake.AnalysisWorkflow/DependencyInjection.cs` (modified): same for `DiagnosisOptions` / `DiagnosisOptionsValidator` and `ModelOptions` / `ModelOptionsValidator`.

**Verify:** `dotnet build` with no warnings; `dotnet test --filter "FullyQualifiedName~Api.IntegrationTests"` green.

### Step 2: Move `LogOptions` to Infrastructure
**Goal:** `LogOptions`, `LogOptionsValidator` and the `Logs` registration live in Infrastructure; Application reads the limits through `ILogLimitsConfigurationProvider`, implemented in Infrastructure.

**Unit tests first**
- `tests/AlertIntake.Application.UnitTests/Logs/LogTrimmerTests.cs` and `LogRetrievalServiceTests.cs` (modified): replace `Options.Create(new LogOptions { ... })` with a substituted `ILogLimitsConfigurationProvider` returning the limits the test needs; rename `_sut` and short helpers; positive path first.
```csharp
private static LogTrimmer CreateLogTrimmer(int maxLines, int maxLineLength, int maxBytes)
{
    var logLimitsConfigurationProvider = Substitute.For<ILogLimitsConfigurationProvider>();
    logLimitsConfigurationProvider.GetMaxLines().Returns(maxLines);
    logLimitsConfigurationProvider.GetMaxLineLength().Returns(maxLineLength);
    logLimitsConfigurationProvider.GetMaxBytes().Returns(maxBytes);
    return new LogTrimmer(logLimitsConfigurationProvider);
}
```
- `tests/AlertIntake.Infrastructure.UnitTests/Logs/LogOptionsValidatorTests.cs` (new, moved from `AlertIntake.Application.UnitTests/Logs/LogOptionsValidatorTests.cs`, which is deleted): positive path first, then `WindowBefore` negative, then `WindowAfter` negative (validator rule order); field `_logOptionsValidator`.
```csharp
[Fact]
public void GivenDefaultOptions_WhenValidate_ThenNoErrors()
{
    // Act
    var result = _logOptionsValidator.TestValidate(new LogOptions());

    // Assert
    result.ShouldNotHaveAnyValidationErrors();
}
```
- No unit test for `LogLimitsConfigurationProvider`: it only returns option values (no logic); its wiring is covered by the API integration tests.

**Implementation**
- `src/Core/AlertIntake.Application/Logs/Services/ILogLimitsConfigurationProvider.cs` (new):
```csharp
public interface ILogLimitsConfigurationProvider
{
    TimeSpan GetWindowBefore();
    TimeSpan GetWindowAfter();
    LogSeverity GetMinimumLevel();
    int GetMaxLines();
    int GetMaxLineLength();
    int GetMaxBytes();
}
```
- `LogTrimmer`, `LogRetrievalService`, `LogsMappingExtensions.ToLogQuery` (modified): take `ILogLimitsConfigurationProvider` instead of `IOptions<LogOptions>` / `LogOptions`; `ToLogQuery(this GetLogsDto request, ILogLimitsConfigurationProvider logLimitsConfigurationProvider)`.
- `src/Infrastructure/AlertIntake.Infrastructure/Logs/LogOptions.cs` (moved from Application, namespace `AlertIntake.Infrastructure.Logs`; defaults stay), `Logs/Validators/LogOptionsValidator.cs` (moved), `Logs/Services/Implementations/LogLimitsConfigurationProvider.cs` (new):
```csharp
public sealed class LogLimitsConfigurationProvider(IOptions<LogOptions> options) : ILogLimitsConfigurationProvider
{
    public TimeSpan GetWindowBefore()
        => options.Value.WindowBefore;
    public TimeSpan GetWindowAfter()
        => options.Value.WindowAfter;
    public LogSeverity GetMinimumLevel()
        => options.Value.MinimumLevel;
    public int GetMaxLines()
        => options.Value.MaxLines;
    public int GetMaxLineLength()
        => options.Value.MaxLineLength;
    public int GetMaxBytes()
        => options.Value.MaxBytes;
}
```
  `LogErrors.WindowNegativeCode` stays in Application (`LogErrors.cs`), referenced from the moved validator.
- `AddInfrastructure` (modified):
```csharp
services.ValidateAndConfigure<LogOptions, LogOptionsValidator>(configuration, LogOptions.SectionName);
services.AddSingleton<ILogLimitsConfigurationProvider, LogLimitsConfigurationProvider>();
```
- `AddApplication` (already cleaned in step 1): remove `AddOptions<LogOptions>()...`; the assembly scan no longer sees `LogOptionsValidator`. `src/Api/AlertIntake.Api/Program.cs` (modified): remove `AddOptions<LogOptions>().BindConfiguration(...)`.

**Verify:** `dotnet build`; `dotnet test` (all projects) green.

### Step 3: AnalysisWorkflow Diagnoses: provider, mapper, validator, prompt factory
**Goal:** Threads 3-14 for the `Diagnoses` area.

**Unit tests first**
- `tests/AlertIntake.AnalysisWorkflow.UnitTests/Diagnoses/DiagnosisInstructionsProviderTests.cs` (modified). Remove `GivenShippedFile_WhenGet_ThenNamesEveryOutcome` and `GivenOtherPath_WhenGet_ThenTextOfThatFile` (threads 7, 9); add the positive path (thread 8); Arrange region as in thread 10; drop the unused `Diagnoses.Enums` using.
```csharp
public sealed class DiagnosisInstructionsProviderTests : IDisposable
{
    [Fact]
    public void GivenInstructionsFile_WhenGet_ThenReturnsFileContent()
    {
        // Arrange
        CreateFile("model instructions");

        // Act
        var instructions = _diagnosisInstructionsProvider.Get();

        // Assert
        instructions.ShouldBe("model instructions");
    }

    #region Arrange

    private const string InstructionsPath = "diagnosis-instructions-provider-tests.md";

    private readonly DiagnosisOptions _diagnosisOptions = new() { InstructionsPath = InstructionsPath };
    private readonly DiagnosisInstructionsProvider _diagnosisInstructionsProvider;

    public DiagnosisInstructionsProviderTests()
    {
        _diagnosisInstructionsProvider = new DiagnosisInstructionsProvider(Options.Create(_diagnosisOptions));
    }

    private void CreateFile(string content)
        => File.WriteAllText(_diagnosisOptions.ToInstructionsFullPath(), content);

    public void Dispose()
        => File.Delete(_diagnosisOptions.ToInstructionsFullPath());

    #endregion
}
```
- `DiagnosisMappingExtensionsTests.cs` (modified, thread 11-12): helper `Reply` becomes `CreateReplyWithJsonAnswer`; order follows `ToDiagnosis` execution order (parse, outcome, blank cause, length):
  1. `GivenJsonFormattedReply_WhenToDiagnosis_ThenReturnsDiagnosisWithOutcomeAndCause` (the fenced reply, positive)
  2. `GivenKnownOutcome_WhenToDiagnosis_ThenReturnsDiagnosisWithParsedCause` (the existing Theory, case-insensitive row kept)
  3. `GivenBadFormattedReply_WhenToDiagnosis_ThenUnreadableError` (Theory: empty, whitespace, plain text, `} nothing {`, `{ not json }`, JSON with null outcome/cause)
  4. `GivenUnknownOutcome_WhenToDiagnosis_ThenUnreadableError`
  5. `GivenBlankCause_WhenToDiagnosis_ThenUnreadableError`
  6. `GivenTooLongCause_WhenToDiagnosis_ThenCauseCutToMaxLength`
```csharp
[Theory]
[InlineData("")]
[InlineData("   ")]
[InlineData("The database is down.")]
[InlineData("} nothing {")]
[InlineData("{ not json }")]
public void GivenBadFormattedReply_WhenToDiagnosis_ThenUnreadableError(string text)
{
    // Arrange
    var reply = new ModelReplyDto(text);

    // Act
    var result = reply.ToDiagnosis();

    // Assert
    result.AsT1.Code.ShouldBe(DiagnosisErrors.UnreadableAnswerCode);
}
```
  `ModelReplyDto.Text` is non-nullable, so "null" is covered by JSON replies with a null outcome or cause (`CreateReplyWithJsonAnswer(null, "cause")` via a nullable-friendly overload in the Arrange region).
- `DiagnosisOptionsValidatorTests.cs` (modified, threads 13-14): `_sut` becomes `_diagnosisOptionsValidator`; positive path first uses a temp file path created in the test (not the shipped file) and is deleted in `Dispose`; negatives follow validator order (empty path, missing file).
- `DiagnosisPromptFactoryTests.cs` (modified): `_sut` to `_diagnosisPromptFactory`; helper `InstructionsProvider` to `CreateInstructionsProvider`; add a first positive test that the alert labels and annotations appear as `key=value` lines; remove the pass-through test `GivenInstructions_WhenCreate_ThenPromptCarriesThem`.

**Implementation**
- `DiagnosisInstructionsProvider.cs` (modified): multi-line summary (thread 4); keep the already wrapped `Lazy<string>` (thread 5, the user's edit stays):
```csharp
/// <summary>
/// Reads the model instructions from the configured file, once.
/// </summary>
```
- Missing file (thread 6): no runtime handling (decision); the start-up validator test above is the answer on the thread.

**Verify:** `dotnet test tests/AlertIntake.AnalysisWorkflow.UnitTests --filter "FullyQualifiedName~Diagnoses"` green.

### Step 4: AnalysisWorkflow other tests
**Goal:** Apply the test rules to the rest of the project's test classes (thread 3 and the "all files" scope).

**Unit tests first** (these steps are the tests themselves)
- `Analysis/AnalysisRunnerTests.cs`: `_sut` to `_analysisRunner`; scenario Arrange (`CollectorReturns(CreateIncident())` and similar) moves into test bodies, helpers in the Arrange region get descriptive names (`NotFound` to `CreateNotFoundError`); order: positives first, then negatives in execution order (collector throws, collector error, diagnosis error, collector error without diagnosis); the test that discards `Record.ExceptionAsync` (around line 96) asserts the captured exception.
```csharp
[Fact]
public async Task GivenIncident_WhenRun_ThenDiagnosesAfterEvidence()
{
    // Arrange
    var incident = CreateIncident();
    _evidenceExecutor.CollectAsync(incident.Id, CancellationToken.None).Returns(incident);

    // Act
    await _analysisRunner.RunAsync(incident.Id, CancellationToken.None);

    // Assert
    await _diagnosisExecutor.Received(1).DiagnoseAsync(incident.Id, CancellationToken.None);
}
```
  (Adapt member names to the actual substitutes in the file; do not change behavior asserted today.)
- `Analysis/IncidentProcessorTests.cs`: `_sut` to `_incidentProcessor`.
- `Diagnoses/DiagnosisServiceTests.cs`: `_sut` to `_diagnosisService`; helpers `Store`, `WithLogs`, `Error` to `StoreIncident`, `CreateIncidentWithLogs`, `CreateError`; negatives in execution order (not found, status not Open, evidence not Collected, model error, unreadable answer, concurrency); the two status tests hitting the same early return become one Theory over `Diagnosed` and `NeedsHuman`.
- `Models/ModelOptionsValidatorTests.cs`: `_sut` to `_modelOptionsValidator`; `Valid` to `ValidOptions`.
- `Models/OpenAiCompatibleMappingExtensionsTests.cs`: helper `Response` to `CreateResponseWithContent`.

**Verify:** `dotnet test tests/AlertIntake.AnalysisWorkflow.UnitTests` green.

### Step 5: Tests in the other projects
**Goal:** Same rules for Application, Infrastructure, Ui and integration tests changed in the PR.

**Unit tests first**
- `Application.UnitTests/Logs/LogRedactorTests.cs`: `_sut` to `_logRedactor`; helper `Entry` to `CreateLogEntry`; the URL-with-credentials positive moves before the plain-message negative.
- `Infrastructure.UnitTests/Logs/Seq/SeqOptionsValidatorTests.cs`: `_sut` to `_seqOptionsValidator`; `Valid` to `ValidOptions`.
- `Infrastructure.UnitTests/Logs/Seq/SeqMappingExtensionsTests.cs`: scenario values (`orders`, `staging`, levels) visible in the test body; `_at` to a descriptive name (`_alertTime`); repeated `"http://seq.test/"` to a `const` in the Arrange region.
- `Ui.UnitTests/Alerts/AlertsMappingExtensionsTests.cs`: order per execution order (`ToListState`: error, empty, list; `ToEvidenceView`: positive Collected first, then NeedsHuman, then not collected / null evidence); helper `Evidence` to `CreateLogEvidence`; status strings from existing constants where available; the literal text assertions for the diagnosis messages stay.
- `Application.UnitTests/Incidents/IncidentTests.cs`: remove the unused `fingerprint` parameter default of `CreateIncident`.
- `Api.IntegrationTests/AlertQueryEndpointTests.cs`, `AlertIntakeApiFactory.cs`: replace status literals with `IncidentStatus` values (as `DiagnosisProcessingTests` does), constants for log level and answer outcome; rename `Cause` to a descriptive constant name; remove the explaining `//` comment (line ~120).

**Verify:** `dotnet test` for `Application.UnitTests`, `Infrastructure.UnitTests`, `Ui.UnitTests`, `Api.IntegrationTests` green.

### Step 6: Magic strings and explaining comments in src
**Goal:** `const string` at the top of the class for messages, markers, prompt tags and executor ids (thread 2 plus the agreed breadth). Routes in `Program.cs` and regex patterns stay.

**Unit tests first:** the existing tests are the safety net and must stay green unchanged (marker and message values are part of their contract: `LogRedactorTests`, validator tests with error codes, `AlertsMappingExtensionsTests`). Run them before and after.

**Implementation** (src files, only literals added or changed in the PR; confirm with `git diff main...HEAD`):
- `src/Ui/AlertIntake.Ui/Alerts/Mappers/AlertsMappingExtensions.cs` (thread 2):
```csharp
private const string NotDiagnosedYetMessage = "Not diagnosed yet. Select the alert again in a moment.";
private const string NoDiagnosisMessage = "No diagnosis.";
```
  plus `"Collected"`, `"NoLogsFound"`, `"alertname"`, `"service"`, `"-"` as constants; remove the explaining comment (line ~37).
- Application: `EvidenceCollector` ("Alert was not found.", missing-label message, "Alert was changed in the meantime."), `IncidentQueryService` (shared "Alert was not found." constant, one definition used by both), `LogEvidence`, `LogRedactor` (`[REDACTED:*]` markers), remove the explaining comment (~line 29).
- Infrastructure: `SeqOptionsValidator`, `LogOptionsValidator` messages; `SeqMappingExtensions` literals and the trailing comment.
- AnalysisWorkflow: `DiagnosisOptionsValidator`, `ModelOptionsValidator`, `DiagnosisMappingExtensions`, `DiagnosisService`, `DiagnosisPromptFactory` (tags), `OpenAiCompatibleModel`, `OpenAiCompatibleMappingExtensions` ("system", "user"), `AnalysisRunner` and `IncidentProcessor` ("Analysis workflow failed."), `EvidenceExecutor` / `DiagnosisExecutor` ids and messages, `DependencyInjection` ("Bearer").
- `Alerts.razor` inline text stays (markup).

**Verify:** `dotnet build` no warnings; `dotnet test` all projects green.

### Step 7: Convention and documentation sync
**Goal:** Docs match the code after steps 1-2.

**Implementation**
- `.claude/conventions/code-style.md` already has the `=>` line-break rule; check that every expression-bodied member and long lambda changed in this refactor has `=>` on its own line (all existing ones in the PR's changed lines were already converted; snippets in this plan show the final form only where it matters).
- `.claude/conventions/architecture.md` (line ~72): replace `services.AddOptions<T>().Bind(...).ValidateWithFluentValidation()` with `services.ValidateAndConfigure<TOptions, TValidator>(configuration, TOptions.SectionName)`; note that options of an area live next to the code that reads their config (Infrastructure for `LogOptions`), with an Application-owned DTO for consumers.
- `documentation/overview.md` / `flow.md` (if they name `LogOptions` in Application or the old method): update; `README.md`: no change expected (no mention found), re-check with `grep -rn "ValidateWithFluentValidation\|LogOptions" README.md documentation`.

**Verify:** `grep -rn "ValidateWithFluentValidation" . --include=*.cs --include=*.md` finds only the historical `.claude/documents/diagnosis/PLAN.md`; `dotnet build` and `dotnet test` green.

## Success criteria coverage

| Success criterion | Covered by (step / test) |
|-------------------|--------------------------|
| `ValidateAndConfigure` (returns `IServiceCollection`) replaces the old extension and manual validator registrations | Step 1 / build + API integration tests |
| `LogOptions` in Infrastructure behind `ILogLimitsConfigurationProvider` | Step 2 / `LogOptionsValidatorTests`, `LogTrimmerTests`, `LogRetrievalServiceTests` |
| No magic strings in changed src files (agreed breadth) | Step 6 / existing tests unchanged and green |
| No `_sut` or abbreviated names | Steps 1-5 / grep `_sut` returns nothing |
| Provider summary and `Lazy` formatting | Step 3 / `GivenInstructionsFile_WhenGet_ThenReturnsFileContent` |
| Missing file handled by start-up validation only, with a test | Step 3 / `DiagnosisOptionsValidatorTests` (missing file negative) |
| `DiagnosisInstructionsProviderTests` positive path, excess tests removed | Step 3 |
| `DiagnosisMappingExtensionsTests` scenario set and order | Step 3 / tests 1-6 |
| `DiagnosisOptionsValidatorTests` positive path | Step 3 |
| `AnalysisRunnerTests` visible Arrange, descriptive helpers | Step 4 |
| All PR test classes follow the rules | Steps 4-5 |
| Build and tests pass with no warnings | Every step's Verify |
| Threads answered after push | Out of this plan: `pr-comments` step 6 via `gitter`, on request |

## Risks and mitigations
- Moving `LogOptions` breaks the build mid-way → do it in one step (step 2) with Application tests switched to a substituted `ILogLimitsConfigurationProvider` first.
- `AddValidatorsFromAssemblyContaining` no longer finds the moved `LogOptionsValidator` → `ValidateAndConfigure` registers it with `TryAddSingleton`; the API integration tests start the host with validation on start.
- Extracting constants changes a message by accident → existing tests assert the values; run them before and after step 6.
- Removed tests lower coverage of the shipped prompt file → accepted by the reviewer (threads 7, 9).
- `Path.Combine` with a relative file name in the provider test depends on `AppContext.BaseDirectory` → the test writes to the full path from `ToInstructionsFullPath()` and deletes it in `Dispose`.
- Parallel test classes writing the same file → each class uses its own file name.

## Open questions
- `IncidentTests.GivenTwoCreations_WhenCreate_ThenEachIncidentHasUniqueNonEmptyId` looks like an excess test; the plan keeps it. Remove it?
- Should `LogRedactorTests` also cover the fail-closed `[REDACTED:timeout]` branch? Not required by the review; the plan does not add it.
- None else; `ValidateAndConfigure` returns `IServiceCollection` and `FluentOptionsValidatorTests` is deleted, as the user asked.
