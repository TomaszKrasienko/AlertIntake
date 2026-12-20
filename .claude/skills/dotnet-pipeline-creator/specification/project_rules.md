# Project rules

Shared by GitLab and GitHub Actions. Win over the platform rules files on conflict.

- A `dotnet format` check is only a check: it must never block later steps.
- Test coverage is shown as its own row (its own job/step), separate from the test jobs.
- Mutation tests (Stryker.NET) run as their own job, parallel to the unit tests, not inside them. Recommended order: build, then unit tests and mutation tests in parallel.

## Project decisions (2026-12-20)

- Documentation file: documentation/ci_cd.md
- Platform: GitHub Actions, GitHub-hosted `ubuntu-latest`
- Branches built: pull requests targeting `main`
- SDK: `global.json` pins 10.0.102 (`rollForward: latestFeature`); the workflow reads it
- NuGet source: nuget.org, cache with `actions/cache` keyed on `Directory.Packages.props` and `global.json` (no lock files)
- Unit test projects: AlertIntake.AnalysisWorkflow.UnitTests, AlertIntake.Application.UnitTests, AlertIntake.Infrastructure.UnitTests, AlertIntake.Ui.UnitTests
- Integration test projects: AlertIntake.Api.IntegrationTests, not in the pipeline yet (out of scope)
- Mutation tests: all unit test projects, thresholds 80/60/50, incremental on PR (`--since:origin/main`), blocking; Stryker.NET 5.2.0 as local tool in `dotnet-tools.json`, config in `stryker-config.json`
- Artifact retention: build 1 day, reports 7 days
- Scope: CI only (build, unit tests, mutation tests); no coverage, format check, secret scan, image or deploy yet
