---
name: dotnet-unit-tests
description: How .NET unit tests are written, formatted, named and run in this repository. Use when writing, changing or reviewing unit tests, or when the user asks to run the unit tests ("napisz testy jednostkowe", "popraw testy", "uruchom testy jednostkowe", "run unit tests"). Runs all unit test projects at once, one test-runner subagent per project. For integration or all tests use test-execution.
---

# dotnet-unit-tests

Language follows `CLAUDE.md`. Invoking this skill to run tests is the user's request to use subagents.

## Conventions

Read the files that match the task before writing or reviewing a test; when writing new tests, read all four.

| File | Covers |
| --- | --- |
| [approach.md](conventions/approach.md) | test-first, what to test and what not, order and number of tests |
| [naming.md](conventions/naming.md) | files, classes, methods, variables, helpers |
| [formatting.md](conventions/formatting.md) | AAA, `#region Arrange`, layout and code style |
| [tools-and-assertions.md](conventions/tools-and-assertions.md) | xUnit, Shouldly, NSubstitute, exceptions, validators, test data |

These files are the only source of the test rules; `.claude/conventions/testing.md` just points here. A new test rule is added to the matching file (with `capture-convention`). Test-related code style and build rules also live in `.claude/conventions/code-style.md` and `build.md`.

## Scripts

One script per unit test project, header `# test-project: <path>`:

- [AlertIntake.AnalysisWorkflow.UnitTests.sh](scripts/AlertIntake.AnalysisWorkflow.UnitTests.sh)
- [AlertIntake.Application.UnitTests.sh](scripts/AlertIntake.Application.UnitTests.sh)
- [AlertIntake.Infrastructure.UnitTests.sh](scripts/AlertIntake.Infrastructure.UnitTests.sh)
- [AlertIntake.Ui.UnitTests.sh](scripts/AlertIntake.Ui.UnitTests.sh)

Arguments are passed to `dotnet test`.

## Run all unit tests

1. **Check the scripts.** List the projects with `git ls-files --cached --others --exclude-standard 'tests/*UnitTests.csproj'`. A project without a script gets one (copy an existing script, change the header and the path, `chmod +x`, add it above). A script whose project is gone is deleted.
2. **Build once:** `dotnet build AlertIntake.slnx`. Subagents must not build, because parallel builds of shared projects lock each other's files. If the build fails, report the errors and stop.
3. **Run in parallel:** launch one `test-runner` subagent per script, **all in a single message**. Prompt: the script path and the option `--no-build`.
4. **Wait** for every agent. Never guess the result of one that has not reported.
5. **Report** one table (project, result, passed, failed, skipped, duration) with a total, then one bullet per failed test with its cause. A project that did not run counts as failed. Do not fix failures unless asked.

To run a single project, run its script directly, without a subagent. Example filter: `<script> --filter "FullyQualifiedName~IncidentTests"`.
