# Naming

## Projects, folders, files, classes

- Project: `tests/<ProjectUnderTest>.UnitTests`.
- Folders and namespaces mirror the project under test: `Logs/Seq/SeqMappingExtensionsTests.cs`.
- Class: `<ClassUnderTest>Tests`, `public sealed class`, one top-level type per file.

## Methods: `Given<State>_When<Action>_Then<Result>`

Three PascalCase segments separated by single underscores. Each name reads as the specification of one behavior, and a reader understands from the test alone why a value is expected.

```
GivenExpiredLease_WhenClaim_ThenReturnsIncident
GivenFiringAlerts_WhenIntake_ThenCreatesIncidentPerAlert
GivenMissingWorkingDirectory_WhenValidate_ThenReturnsError
```

## The name explains every assertion

Every assertion must follow from the `Then` segment. One that does not gets its own test.

```csharp
public void GivenRepository_WhenToCloneCommand_ThenReturnsShallowCloneArgumentsWithSymlinksDisabled()

public void GivenRepository_WhenToCloneCommand_ThenReturnsGitTerminalPromptEnvironmentValueAsZero()
```

Asserting `GIT_TERMINAL_PROMPT` inside the first test would be unexplained.

## Name what our code does, not the effect elsewhere

- Good: `ThenReturnsGitTerminalPromptEnvironmentValueAsZero`
- Bad: `ThenGitFailsInsteadOfAskingForCredentials`

## Variables, fields, constants

- No abbreviations. No `_sut`: name the system under test after its role (`_analysisRunner`, `_sourceCodeOptionsValidator`).
- A service carries its role: `evidenceExecutor`, not `evidence`; `logRetrievalService`, not `logs`.

## Helpers

A helper name says what it creates: `CreateIncident`, `CreateNotFoundError`, `CreateOptionsWithRepository`, `CreateReplyWithJsonAnswer`. Not `Reply`, `Provider` or `Options`.
