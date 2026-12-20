# Interview catalogue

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
| A2 | Protected / built branches | `main`, `develop` |
| A3 | Solution layout: monorepo or single solution; which `.sln` | detected |
| A4 | GitLab tier (Free / Premium / Ultimate) - decides which MR widgets exist | Free |
| A5 | Runners: shared/self-hosted, Docker executor or Kubernetes, distributed cache? | Docker executor, no distributed cache |

## Series B - Build and tests

| ID | Question | Default |
| --- | --- | --- |
| B1 | Confirm the detected unit test projects (matrix entries) and integration test projects | detected by name `*.Tests`/`*.Units`/`*.Integration` |
| B2 | Integration test needs (Testcontainers/DinD, database service) | none / DinD when Testcontainers found |
| B3 | Coverage tool and method; threshold and whether it blocks | Coverlet + ReportGenerator, no threshold, not blocking |
| B4 | Versioning: from git tags (needs `GIT_DEPTH: 0`) or static | static |
| B5 | NuGet sources (private feed, credentials via which variable) | nuget.org |
| B6 | Mutation tests (Stryker.NET): which projects, thresholds high/low/break, incremental `--since` on MRs or full, blocking or not | all unit test projects, 80/60/50, incremental on MR + full on default branch, blocking |

## Series C - Quality and security

| ID | Question | Default |
| --- | --- | --- |
| C1 | Format check: `dotnet format` mode (whitespace / style / analyzers) | whitespace; informational (project rule) |
| C2 | Static analysis: SonarQube, Roslyn+SARIF->CodeClimate, or analyzers in build only | analyzers in build |
| C3 | Secret scan tool | GitLab secret detection template |
| C4 | Dependency / image vulnerability scan; blocking severity | `dotnet list package --vulnerable`, Trivy for image; block on High+ |

## Series D - Artifacts, delivery, triggers

| ID | Question | Default |
| --- | --- | --- |
| D1 | Artifact lifetime per type (build output, test reports, coverage) | build 1 day, reports 1 week, coverage 1 week |
| D2 | Scope: CI only, or CI + image publish, or + minimal deploy (target, manual or auto) | CI + image publish |
| D3 | Image registry, naming, tags (`$CI_COMMIT_SHA` + `latest`), cleanup policy | GitLab registry, keep last 20 SHA tags |
| D4 | Triggers per context: MR, default branch, tag, schedule | MR: CI; default branch: CI + publish; tag: release; no schedule |
| D5 | Deploy target and auth (Azure OIDC?), approvals | none (skip when D2 has no deploy) |
