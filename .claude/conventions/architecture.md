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

Model entities (e.g. `Incident`) as classes with a private constructor and a static `Create` factory method that enforces invariants (guard clauses, generated id, initial status). Entities get their own unit tests (`<Entity>Tests`).

**Why:** An entity can only be built in a valid state, and creation rules live in one tested place.
**How to apply:** `public static Incident Create(...)` validates arguments (e.g. `ArgumentException.ThrowIfNullOrWhiteSpace`), sets `Id` and initial `Status`, then calls the private constructor; properties have no public setters.

## No exceptions for control flow: return OneOf

Do not use exceptions for expected failures (validation errors, not found, conflicts). Operations that can fail return `OneOf<TResult, ErrorDto>`, where `ErrorDto` carries an error code, a message and optional details.

**Why:** Failures are part of the method signature, callers must handle them, and there is no hidden control flow.
**How to apply:** `ErrorDto` is `record ErrorDto(string Code, string Message, IReadOnlyDictionary<string, string[]> Details)`; mappings to and from it are extension methods (see "Mappers are extension methods"); error codes are constants per area (e.g. `AlertErrors.InvalidBatchCode = "alerts.invalid_batch"`). Callers handle results with plain control flow, not `.Match(...)` lambdas: `if (outcome.TryPickT1(out var error, out var result)) { return ...; }`, then continue with `result` (e.g. `return error.ToValidationProblem();` → `400` with `code` in the problem details). Guard clauses for programmer errors (e.g. `ArgumentException.ThrowIfNullOrWhiteSpace` in an entity's `Create`) may still throw: they signal bugs, not expected input.

## Folder layout per area: DTOs, Validators, Enums, Services

Data-transfer records end with `Dto` and live in `<Area>/DTOs/`; enums live in `<Area>/Enums/`; service interfaces live in `<Area>/Services/` and their implementations in `<Area>/Services/Implementations/`; FluentValidation validators live next to what they validate, in `<Area>/DTOs/Validators/`, named after the validated type without the `Dto` suffix plus `Validator` (e.g. `AlertBatchDto` → `AlertBatchValidator`). Namespaces follow folders.

**Why:** Predictable location and naming for each kind of type in every area.
**How to apply:** e.g. `Alerts/DTOs/AlertBatchDto.cs` (`AlertIntake.Application.Alerts.DTOs`), `Alerts/Enums/AlertStatus.cs`, `Alerts/Services/IAlertIntakeService.cs`, `Alerts/Services/Implementations/AlertIntakeService.cs`, `Alerts/DTOs/Validators/AlertBatchValidator.cs` (`AlertIntake.Application.Alerts.DTOs.Validators`).

## Mappers are extension methods

All mappings between types are extension methods in a separate static class, never instance methods on DTOs or entities. Put them in `<Area>/Mappers/<Area>MappingExtensions.cs`.

**Why:** DTOs stay plain data; mapping code is in one predictable place per area.
**How to apply:** e.g. `Alertmanager/Mappers/AlertmanagerMappingExtensions.cs` (`AlertmanagerWebhookRequestDto.ToAlertBatch()`, `AlertmanagerAlertDto.ToIncomingAlert()`), `Common/Mappers/CommonMappingExtensions.cs` (`ValidationResult.ToErrorDto(...)` in Application, `ErrorDto.ToValidationProblem()` in Api). Mappers with logic get unit tests named `<Area>MappingExtensionsTests`; mappers in a project without a unit test project are covered by its integration tests.
