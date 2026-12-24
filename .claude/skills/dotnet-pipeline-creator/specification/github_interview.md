# Interview catalogue (GitHub Actions)

Ask only what no knowledge source answers. First option of each question is the recommended default. 3-5 questions per series; if fewer remain, merge into the next series.

## Contents
- Series A - Project and output
- Series B - Build and tests
- Series C - Quality and security
- Series D - Artifacts, delivery, triggers

## Series A - Project and output

| ID | Question | Default |
| --- | --- | --- |
| A1 | Path of the human documentation file | `Documentation/ci_cd.md` |
| A2 | Pull request target branches / built branches | `main` |
| A3 | Solution layout: monorepo or single solution; which `.sln`/`.slnx` | detected |
| A4 | Repository plan (Free / Team / Enterprise) and visibility - decides code scanning, required reviewers on environments | Free, private |
| A5 | Runners: GitHub-hosted (`ubuntu-latest`) or self-hosted | GitHub-hosted `ubuntu-latest` |

## Series B - Build and tests

| ID | Question | Default |
| --- | --- | --- |
| B1 | Confirm the detected unit test projects (matrix entries) and integration test projects | detected by name `*.Tests`/`*.UnitTests`/`*.IntegrationTests` |
| B2 | Integration test needs (Testcontainers, service containers, database) | none / Docker on the runner when Testcontainers found |
| B3 | Coverage tool and method; threshold and whether it blocks | Coverlet + ReportGenerator, no threshold, not blocking |
| B4 | Versioning: from git tags (needs `fetch-depth: 0`) or static | static |
| B5 | NuGet sources (private feed, credentials via which secret) | nuget.org |
| B6 | Mutation tests (Stryker.NET): which projects, thresholds high/low/break, incremental `--since` on PRs or full, blocking or not | all unit test projects, 80/60/50, incremental on PR + full on default branch, blocking |

## Series C - Quality and security

| ID | Question | Default |
| --- | --- | --- |
| C1 | Format check: `dotnet format` mode (whitespace / style / analyzers) | whitespace; informational (project rule) |
| C2 | Static analysis: SonarQube/SonarCloud, Roslyn+SARIF to code scanning, or analyzers in build only | analyzers in build |
| C3 | Secret scan tool | GitHub secret scanning push protection (no job); gitleaks action if unavailable |
| C4 | Dependency / image vulnerability scan; blocking severity | `dotnet list package --vulnerable`, Trivy for image; block on High+ |

## Series D - Artifacts, delivery, triggers

| ID | Question | Default |
| --- | --- | --- |
| D1 | Artifact retention per type (build output, test reports, coverage, mutation reports) | build 1 day, reports 7 days, coverage 7 days, mutation 7 days |
| D2 | Scope: CI only, or CI + image publish, or + minimal deploy (target, manual or auto) | CI only |
| D3 | Image registry, naming, tags (`github.sha` + `latest`), cleanup | GHCR, keep last 20 SHA tags |
| D4 | Triggers per context: pull request, default branch, tag, schedule | PR to default branch: CI; nothing else |
| D5 | Deploy target and auth (Azure OIDC?), environment approvals | none (skip when D2 has no deploy) |
