# pr-6-review: business exploration

## Context
- Pull request #6 (`feature/diagnosis`, https://github.com/TomaszKrasienko/AlertIntake/pull/6) has 14 unresolved review comments from the PR author.
- The comments mix local fixes with general rules; the author wants a full refactor of all files changed in the PR, not only the commented lines.
- Update after code exploration: the user decided that `LogOptions` (the options object, its validator and registration) belongs in Infrastructure, and that `ValidateAndConfigure` also registers the `IValidator<T>`.
- General rules were captured as conventions first: `code-style.md` (no abbreviations such as `_sut`, no magic strings) and `testing.md` (Arrange visible in the test body with descriptive helper names; positive path first, negatives in execution order, no excess tests).

## Goal
- Bring PR #6 in line with the review so it can be approved and merged.
- Make the new conventions hold across the whole PR, so the same comments do not come back.

## Actors
- **Reviewer / PR author:** wrote the comments, decides when a thread is resolved.
- **Developer (agent):** applies the refactor and replies on the threads after push.

## Expected outcome
- Every review thread is addressed: fixed as requested, or answered with a short justification.
- Code and tests in the PR follow the new conventions, not only at the commented lines.
- No behavior change beyond what the threads ask for.

## Success criteria
- Options registration uses one `ValidateAndConfigure` extension that binds the configuration section, registers the `IValidator<T>` and adds start-up FluentValidation; `ValidateWithFluentValidation` and the manual `AddSingleton<IValidator<...>>` lines are gone from all registrations.
- `LogOptions`, `LogOptionsValidator` and the `Logs` options registration live in Infrastructure; `AddApplication` and `Program.cs` no longer bind or validate `LogOptions`; Application keeps working through `ILogLimitsConfigurationProvider`, owned by Application and implemented in Infrastructure.
- No magic strings left in the changed src files: user and error messages, redaction markers, prompt tags and executor ids are `const string` at the top of their class (the "Not diagnosed yet…" message included). HTTP routes in `Program.cs` and regex patterns stay as they are. The Ui test keeps the literal text as the specification.
- No `_sut` or other abbreviated names in the changed files; the system under test is named after its role.
- `DiagnosisInstructionsProvider` has a multi-line XML summary and the wrapped `Lazy<string>` formatting.
- A missing instructions file is covered by start-up options validation only; the validator has a test for it.
- `DiagnosisInstructionsProviderTests`: a positive-path test (write file, read via provider, assert content); the "shipped file names every outcome" and "other path" tests are removed; Arrange region as in the review example.
- `DiagnosisMappingExtensionsTests` covers: JSON-formatted reply, known outcome (positive), then unreadable reply (bad format, blank, null, empty), unknown outcome, maximum cause length (negative, in this order); helper named `CreateReplyWithJsonAnswer`.
- `DiagnosisOptionsValidatorTests` has a positive-path test.
- `AnalysisRunnerTests` keeps scenario Arrange in the test body; helpers have descriptive names.
- All test classes in the PR follow positive-first order, visible Arrange and no excess tests.
- `dotnet build` and `dotnet test` pass with no warnings.
- After push, each handled thread gets a reply (`Done` or a justification).

## Scope
- **In:**
  - All source and test files changed in PR #6 (diff `main...HEAD`), only where a rule is violated.
  - The 14 review threads.
  - Moving `LogOptions` with its validator and registration to Infrastructure.
  - Convention updates already made (`code-style.md`, `testing.md`, `CLAUDE.md` index).
- **Out:**
  - Files outside the PR.
  - New features or behavior changes (diagnosis logic, API, UI behavior).
  - Runtime handling of a deleted instructions file.
  - Commit, push and thread replies without the user's request.
  - Resolving threads (the reviewer's call).

## Business flow

```mermaid
flowchart LR
    A[14 review threads] --> B[Conventions captured]
    B --> C[Plan: test-first refactor of PR files]
    C --> D[Implement step by step]
    D --> E[Build and tests green]
    E --> F[Commit and push on request]
    F --> G[Reply Done / justification per thread]
```

## Constraints and risks
- Refactor of 85 changed files: risk of accidental behavior change → keep tests green after each step and change only where a rule is violated.
- Threads 8 and 9 conflict with the older positive-path-by-file-content tests: removing tests lowers coverage of the shipped prompt file → accepted by the reviewer ("excess test").
- `DiagnosisInstructionsProvider.cs` has an uncommitted manual edit (thread 5 formatting) → read the current file, do not revert it.
- `LogOptions` is used by Application services (`LogTrimmer`, `LogRetrievalService`, `LogsMappingExtensions`) and Infrastructure references Application, not the other way round → moving the type needs an Application-owned abstraction for the log limits; this is a design choice the plan must state and the user confirm.
- `ValidateAndConfigure` registering `IValidator<T>` must not clash with the assembly scan in `AddApplication` (`AddValidatorsFromAssemblyContaining`) → the LogOptions validator moves out of that scan or the registration uses `TryAdd`.
- Moving `LogOptions` changes namespaces and its unit tests (`LogOptionsValidatorTests`, `LogTrimmerTests`, `LogRetrievalServiceTests`, `FluentOptionsValidatorTests`) → tests move or are updated with it.

## Decisions
- How should `ValidateAndConfigure` look? → Bind + validate: one extension binds the config section and adds FluentValidation start-up validation; replaces `ValidateWithFluentValidation` everywhere.
- What if the instructions file is missing? → Fail at start-up only (existing options validation, `InstructionsFileMissingCode`); no extra runtime handling; add a validator test.
- Scope of the refactor → all files changed in PR #6.
- Feature name → `pr-6-review`.
- Where does `LogOptions` live? → In Infrastructure: the options object, its validator and the registration (user: "Rejestracja oraz obiekt options"). Application reaches the limits through an abstraction (to be designed in the plan).
- Should `ValidateAndConfigure` register `IValidator<T>`? → Yes (supersedes the earlier "Bind + validate" wording only in adding the validator registration).
- Ui message test → keeps the literal text; the const stays private.
- Magic strings breadth → messages, markers, prompt tags, executor ids; not HTTP routes or regex patterns.
- Convention: no abbreviations in names (`_sut` → role name) → added to `code-style.md`; `testing.md` example updated.
- Convention: magic strings as `const string` at the top of the class → added to `code-style.md`.
- Convention: Arrange visible in the test body, descriptive helper names → added to `testing.md`.
- Convention: positive path first, negatives in execution order, no excess tests → added to `testing.md`.

## Open questions
- None identified. Decided: Application owns `ILogLimitsConfigurationProvider` (one method per limit), implemented in Infrastructure; `ValidateAndConfigure` returns `IServiceCollection`; `FluentOptionsValidatorTests` is deleted (it only tested registration plumbing).
