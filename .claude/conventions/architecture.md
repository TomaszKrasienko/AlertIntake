# Architecture

## Repositories have no logic

Repositories only delegate to the underlying storage (e.g. a concurrent collection, later a database); they contain no business logic. Mark repository implementations with `[ExcludeFromCodeCoverage]`.

**Why:** Logic belongs in services, where it is unit tested; repositories stay trivial and swappable.
**How to apply:** Rules such as deduplication or filtering live in the service; a repository method maps one-to-one to a storage operation (e.g. `ConcurrentDictionary.TryAdd`).

## Validation with FluentValidation

Validate input with FluentValidation validators (`AbstractValidator<T>`), injected as `IValidator<T>` into the service that needs them.

**Why:** One consistent validation style; validators are small, separately testable classes.
**How to apply:** Each validator has its own `<Validator>Tests` class; service tests substitute `IValidator<T>` with NSubstitute. Register validators in the project's DI extension.
Every rule sets both `.WithErrorCode(...)` and `.WithMessage(...)`. Error codes are constants in the area's `<Area>Errors` class (e.g. `AlertErrors.FingerprintRequiredCode = "alerts.fingerprint_required"`); validator tests assert the code with `.WithErrorCode(...)`.

## Entities: private constructor and static Create

Model entities (e.g. `Incident`) as classes with a private constructor and a static `Create` factory method that sets the generated id and the initial status. Entities get their own unit tests (`<Entity>Tests`).

**Why:** An entity can only be built in a valid state, and creation rules live in one tested place.
**How to apply:** `public static Incident Create(...)` sets `Id` and initial `Status`, then calls the private constructor; properties have no public setters. Entities do not check for empty strings (see `code-style.md`).

## No exceptions for control flow: return OneOf

Do not use exceptions for expected failures (validation errors, not found, conflicts). Operations that can fail return `OneOf<TResult, ErrorDto>`, where `ErrorDto` carries an error code, a message and optional details.

**Why:** Failures are part of the method signature, callers must handle them, and there is no hidden control flow.
**How to apply:** `ErrorDto` is `record ErrorDto(string Code, string Message, IReadOnlyDictionary<string, string[]> Details)`; mappings to and from it are extension methods (see "Mappers are extension methods"); error codes are constants per area (e.g. `AlertErrors.InvalidBatchCode = "alerts.invalid_batch"`). Callers handle results with plain control flow, not `.Match(...)` lambdas: `if (outcome.TryPickT1(out var error, out var result)) { return ...; }`, then continue with `result` (e.g. `return error.ToValidationProblem();` → `400` with `code` in the problem details). Guard clauses for programmer errors (e.g. an empty collection where at least one item is required) may still throw: they signal bugs, not expected input.

## Folder layout per area: DTOs, Validators, Enums, Services

Data-transfer records end with `Dto` and live in `<Area>/DTOs/`; enums live in `<Area>/Enums/`; service interfaces live in `<Area>/Services/` and their implementations in `<Area>/Services/Implementations/`; FluentValidation validators live next to what they validate, in `<Area>/DTOs/Validators/`, named after the validated type without the `Dto` suffix plus `Validator` (e.g. `AlertBatchDto` → `AlertBatchValidator`). Namespaces follow folders.

**Why:** Predictable location and naming for each kind of type in every area.
**How to apply:** e.g. `Alerts/DTOs/AlertBatchDto.cs` (`AlertIntake.Application.Alerts.DTOs`), `Alerts/Enums/AlertStatus.cs`, `Alerts/Services/IAlertIntakeService.cs`, `Alerts/Services/Implementations/AlertIntakeService.cs`, `Alerts/DTOs/Validators/AlertBatchValidator.cs` (`AlertIntake.Application.Alerts.DTOs.Validators`).

## Mappers are extension methods

All mappings between types are extension methods in a separate static class, never instance methods on DTOs or entities. Put them in `<Area>/Mappers/<Area>MappingExtensions.cs`.

**Why:** DTOs stay plain data; mapping code is in one predictable place per area.
**How to apply:** e.g. `Alertmanager/Mappers/AlertmanagerMappingExtensions.cs` (`AlertmanagerWebhookRequestDto.ToAlertBatch()`, `AlertmanagerAlertDto.ToIncomingAlert()`), `Common/Mappers/CommonMappingExtensions.cs` (`ValidationResult.ToErrorDto(...)` in Application, `ErrorDto.ToValidationProblem()` in Api). Mappers with logic get unit tests named `<Area>MappingExtensionsTests`; mappers in a project without a unit test project are covered by its integration tests.

## AI code lives in the workflow project

Everything AI-related (model port, model DTOs, prompts, reply parsing, diagnosis rules, model provider adapters) lives in `AlertIntake.AnalysisWorkflow`, not in `Application` or `Infrastructure`. Domain state on the incident (e.g. statuses, the diagnosis text) stays in `Application`.

**Why:** AI concerns stay in one project; the application core knows nothing about models or providers.
**How to apply:** e.g. `ILanguageModel`, `DiagnosisPromptFactory` and `OpenAiCompatibleModel` go to `AlertIntake.AnalysisWorkflow`; `Incident.MarkNeedsSourceCode()` stays in `Application`. Provider-specific packages are referenced by the workflow project.

## Prompts live in files, not in code

Model instructions are not hardcoded in C#. Each prompt is a Markdown file in `<Area>/Prompts/` of `AlertIntake.AnalysisWorkflow`, copied to the output and read at startup from a configured path.

**Why:** A prompt can be reviewed and changed on its own, without touching code.
**How to apply:** e.g. `Diagnoses/Prompts/diagnosis.md`, read by `DiagnosisInstructionsFile` and injected into `DiagnosisPromptFactory`. Test that the shipped file names every value the code accepts in the answer.

## No hardcoded file paths

Do not hardcode file or directory paths in code; they come from configuration. A relative path resolves against the application directory, and a missing setting stops the start.

**Why:** Where files live depends on the deployment, not on the code.
**How to apply:** e.g. `Diagnosis:InstructionsPath` in `appsettings.json`, bound to `DiagnosisOptions`. Routes defined by a provider's HTTP API (e.g. `chat/completions`) are not file paths.

## Options are immutable, validated records

Options are `sealed record`s with `init` properties. Mandatory values are `required` (never a `string.Empty` default) and checked at startup by a FluentValidation validator in `<Area>/Validators/`. Options reach services through constructor-injected `IOptions<T>`; a service that uses configuration is not a static class.

**Why:** Configuration never changes at runtime, and a wrong setting must stop the start instead of failing on first use.
**How to apply:** Register with `services.ValidateAndConfigure<TOptions, TValidator>(configuration, TOptions.SectionName)` (Infrastructure, `Common/ServiceCollectionOptionsExtensions.cs`): it binds the section, registers the validator and validates on start. Options and their validators live in Infrastructure (or the area that reads the configuration); Application reads values through an interface it owns, e.g. `ILogLimitsConfigurationProvider` for `LogOptions`.
