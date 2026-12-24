# CI/CD pipeline

## 1. Overview

A GitHub Actions workflow (`.github/workflows/ci.yml`) runs on every pull request targeting `main`. It builds the solution once in Release, then runs the unit tests and the Stryker.NET mutation tests in parallel, one matrix entry per unit test project. It runs on GitHub-hosted `ubuntu-latest` runners. Scope is CI only: no image publish and no deploy.

## 2. Project decisions

| Topic | Decision | Source |
| --- | --- | --- |
| Trigger | `pull_request` to `main` | user request |
| SDK | `global.json`, 10.0.102, `rollForward: latestFeature` | interview |
| Branches | `main` only | user request |
| Mutation tests | Stryker.NET 5.2.0, thresholds 80/60/50, incremental `--since:origin/main`, blocking | interview |
| Artifact retention | build 1 day, reports 7 days | interview |
| NuGet source | nuget.org, `actions/cache` keyed on `Directory.Packages.props` | project_rules.md |
| Coverage | not in scope | user request |

## 3. Artifact lifecycle

```mermaid
flowchart LR
    SRC[Source + global.json] --> RESTORE[restore]
    NUGET[(NuGet cache)] <--> RESTORE
    RESTORE --> BUILD[build -c Release]
    BUILD -->|bin/obj, retention 1 day| UT[unit tests]
    UT -->|TRX, retention 7 days| CHECKS[PR checks]
    SRC --> MUT[mutation tests]
    NUGET <--> MUT
    MUT -->|html, json, markdown, retention 7 days| SUMMARY[job summary + artifact]
```

The build job uploads `bin/obj` for the unit-test jobs, which run with `--no-build`. Those jobs also restore NuGet packages: without them `dotnet test` does not recognise the project as a test project, runs nothing and exits with code 0. Stryker builds the code itself because it compiles mutated variants; it does not use the build artifact. Test results are TRX files shown as one check per project. Mutation reports are HTML, JSON and Markdown; the Markdown report is appended to the job summary.

## 4. Pipeline sequence

```mermaid
sequenceDiagram
    participant Dev as Developer
    participant GH as GitHub
    participant R as Runner
    Dev->>GH: open / update pull request to main
    GH->>R: on: pull_request starts the workflow
    R->>R: build (restore, build Release, upload bin/obj)
    par Parallel: unit tests (strategy.matrix)
        R->>R: AlertIntake.AnalysisWorkflow.UnitTests
    and
        R->>R: AlertIntake.Application.UnitTests
    and
        R->>R: AlertIntake.Infrastructure.UnitTests
    and
        R->>R: AlertIntake.Ui.UnitTests
    and Parallel: mutation tests (strategy.matrix)
        R->>R: Stryker per unit test project
    end
    R-->>GH: checks (TRX) and job summaries (mutation score)
```

Parallel: the four unit-test jobs and the four mutation jobs all start once `build` finishes. Sequential: `build` first, so a compile error stops everything early.

## 5. Jobs and stages

| Job | Needs | Blocking | Artifacts |
| --- | --- | --- | --- |
| `build` | none | yes | `build` (1 day) |
| `unit-tests` (matrix of 4) | `build` | yes | `test-results-<project>` (7 days) |
| `mutation-tests` (matrix of 4) | `build` | yes, `break` threshold 50 | `mutation-<project>` (7 days) |

## 6. What runs where

| Context | Jobs |
| --- | --- |
| Pull request to `main` | `build`, `unit-tests`, `mutation-tests` |
| Default branch | none |
| Tag | none |
| Schedule | none |

A new push to the same pull request cancels the previous run (`concurrency`).

## 7. Variables and secrets

None. The workflow uses only the default `GITHUB_TOKEN` with `contents: read`, plus `checks: write` in `unit-tests` for the test report.

## 8. Open items and manual GitHub settings

- Branch protection on `main`: require the checks `build`, `unit-tests (<project>)` and `mutation-tests (<project>)`. Names of matrix jobs include the project name.
- Mutation tests are incremental on pull requests. A full run on `main` or on a schedule is not set up yet.
- `AlertIntake.Api.IntegrationTests` is not part of the pipeline.
- Coverage, format check, secret scan and image publish are not set up.
