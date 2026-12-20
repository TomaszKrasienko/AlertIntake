# GitHub Actions + .NET pipeline rules

Good-practice rules for the agent. Each rule is imperative; the line after "Why" gives the reason so exceptions can be judged. Project-specific decisions live in `project_rules.md` and win on conflict.

## Contents
- Dictionary
- Knowledge-source items (index)
- 1. Structure and reuse
- 2. Build (.NET)
- 3. Restore and cache
- 4. Fail fast and gates
- 5. Tests
- 6. Coverage
- 7. Code quality and formatting
- 8. Artifacts and build-once
- 9. Delivery (images)
- 10. Workflow and triggers
- 11. Secrets, tokens and permissions
- 12. Mutation tests (Stryker.NET)
- Manual settings

## Dictionary

- **Knowledge source (KS):** this `specification/` folder, or existing `.github/workflows/*` and the reusable workflows / composite actions they call.
- **Gate:** a job whose failure must stop the workflow (build, tests, scans). A gate never has `continue-on-error: true`.
- **[KS]:** the value must come from a knowledge source. If it is missing, ask the user in the interview; never invent it.

## Knowledge-source items (index)

| Item | Used in |
| --- | --- |
| Built branches / PR target branches (e.g. `main`) | 1, 10 |
| NuGet package source | 1 |
| Runner type: GitHub-hosted or self-hosted | 3 |
| Coverage calculation method, threshold, blocking or not | 6 |
| Static analysis tool (SonarQube/SonarCloud or none) | 7 |
| Repository plan (Free / Team / Enterprise) - decides branch protection and environment features | 7, 10 |
| Artifact retention per artifact type | 8 |
| Mutation testing: projects, thresholds, incremental or full, blocking or not | 12 |

## 1. Structure and reuse

- Trigger only on the branches named in the project docs. **[KS]**
  Why: other branches waste runner minutes.
- Take the NuGet package source from the knowledge source. **[KS]**
- Keep shared values (`DOTNET_NOLOGO`, `NUGET_PACKAGES`) in workflow-level `env`.
- One workflow file per concern is fine for small repos (`ci.yml`). Extract repeated steps to a reusable workflow (`on: workflow_call`) or a composite action only when used in two or more places.
  Why: indirection costs readability.
- Unit tests: one job with `strategy.matrix`, one entry per unit test project, `fail-fast: false`. Each failure shows as its own check.
  Why: no copied jobs. Cost: every job pays runner start and artifact download; with many tiny projects (more than ~8) mention in the docs that one job may be faster.
- Integration tests: a separate job, never part of the unit matrix.
  Why: different dependencies, triggers and duration.

## 2. Build (.NET)

- Use `actions/setup-dotnet` with `global-json-file: global.json`. Do not hardcode the SDK version.
- Pass `-p:ContinuousIntegrationBuild=true` (deterministic build), `-p:Version=...`, `-p:SourceRevisionId=${{ github.sha }}`.
- Use `fetch-depth: 0` in `actions/checkout` only when versioning comes from git (GitVersion, MinVer, Nerdbank) or Stryker runs with `--since`.
  Why: the default shallow clone drops tags and history.
- Set `DOTNET_NOLOGO=1` and `DOTNET_CLI_TELEMETRY_OPTOUT=1`.
- Recommend `TreatWarningsAsErrors` and `EnforceCodeStyleInBuild` in `Directory.Build.props`.
  Why: quality enforced in the build is cheaper than a separate job.

## 3. Restore and cache

- Run `dotnet restore` as a separate step.
  Why: package problems give clearer errors.
- Add `--locked-mode` when a `packages.lock.json` exists.
- Use the built-in cache of `actions/setup-dotnet` (`cache: true`, `cache-dependency-path: '**/packages.lock.json'`). Without lock files use `actions/cache` keyed on `hashFiles('**/Directory.Packages.props')`.
- Treat cache as best-effort; only artifacts guarantee hand-over between jobs.
- Self-hosted ephemeral runners keep no cache between runs. Ask which runner type is used. **[KS]**

## 4. Fail fast and gates

- Make tests depend on build (`needs: build`). Make tests and scans block publish and deploy.
- Cheap jobs (format, secret scan) have no `needs` so they start immediately.
- Cancel obsolete runs with `concurrency: { group: ${{ github.workflow }}-${{ github.ref }}, cancel-in-progress: true }` (not for publish or deploy jobs).
  Why: a newer commit frees runners.
- Never put `continue-on-error: true` on a gate.
- Project exception: a `dotnet format` check is informational, does not block later steps and may use `continue-on-error: true`.

## 5. Tests

- Run unit and integration tests separately.
- Write results as TRX (`--logger "trx;LogFileName=<project>.trx"`) and publish them with a test-report action (e.g. `dorny/test-reporter`, `if: success() || failure()`) so each project is a separate check row. Upload the TRX files as artifacts with `if: always()`.
  Why: results appear on the PR and reports exist even after failed tests. Needs `checks: write` permission for that job only.
- Add `--blame-hang-timeout`.
  Why: a hung test leaves a dump instead of a silent job timeout.

## 6. Coverage

- Take the calculation method, the threshold and whether it blocks from the knowledge source; if missing, ask. **[KS]**
- Collect with Coverlet (`--collect:"XPlat Code Coverage"`), merge with ReportGenerator in one job (`needs: unit-tests`).
- Write the summary to `$GITHUB_STEP_SUMMARY` (ReportGenerator `MarkdownSummaryGithub`) and upload the Cobertura file as an artifact. A PR comment is optional and needs `pull-requests: write`.
- Run coverage as its own job so it shows as a separate row (project rule).

## 7. Code quality and formatting

- Default: `dotnet format --verify-no-changes` plus analyzers in the build with warnings-as-errors. The signal is a red job.
- If the company uses SonarQube/SonarCloud, use it. **[KS]**
- GitHub code scanning accepts SARIF: Roslyn analyzers (`-p:ErrorLog=...`) -> `github/codeql-action/upload-sarif`. Availability on private repos depends on the plan. **[KS]**
- `dotnet format` in style/analyzers mode needs restore; `dotnet format whitespace` does not.

## 8. Artifacts and build-once

- Build once: the build job uploads `bin/obj` with `actions/upload-artifact`; test jobs download it and run with `--no-build`.
  Why: without the flag MSBuild usually recompiles, because a fresh checkout changes file timestamps.
- Conditions for `--no-build` to work: the same `-c Release` in build and tests; the same SDK; the same workspace path in all jobs (`obj/` holds absolute paths; hosted runners use the same one).
- Measure whether it pays off: on a small solution upload and download of `bin/obj` can take longer than compiling. Say so in the docs.
- Set `retention-days` per artifact type from the knowledge source; if missing, agree it with the user. **[KS]**
- Never pass a Docker image as a `.tar`. Push it with the commit SHA tag, scan it, and promote the same digest.
- A multi-stage Dockerfile with `dotnet publish` compiles a second time and breaks build-once. Prefer a Dockerfile that copies the published output; if the user keeps multi-stage, record it as a conscious exception.

## 9. Delivery (images)

- Tag every image twice: `${{ github.sha }}` (full history) and `latest` (convenience, mutable).
- Registry: GHCR by default. Add a cleanup note (e.g. `actions/delete-package-versions`) to the docs.
  Why: SHA tags accumulate indefinitely.
- Keep deploy minimal: a job bound to an `environment` with required reviewers, after all gates.

## 10. Workflow and triggers

- Define `on:` explicitly. Pull-request CI: `pull_request: branches: [<target>]`. Add `push` on the default branch only if publish is in scope.
  Why: both `push` and `pull_request` on the same branch run the workflow twice.
- Document a "what runs where" matrix for pull request, default branch, tag and, if used, schedule.
- Set `timeout-minutes` per job.
- In a monorepo use `paths:` filters. A required check that is skipped by `paths:` stays pending; mention this in the docs.
- Pull requests from forks get a read-only token and no secrets; do not publish from them.

## 11. Secrets, tokens and permissions

- Set `permissions: contents: read` at workflow level and widen per job (`checks: write`, `packages: write`, `id-token: write`).
  Why: least privilege for `GITHUB_TOKEN`.
- Pin third-party actions to a full commit SHA with the version in a comment; first-party `actions/*` may use a major tag.
- Registry login: `GITHUB_TOKEN` with `docker/login-action`, not a PAT.
- Cloud (Azure): OIDC with `id-token: write` and `azure/login` instead of stored secrets.
- Never echo secrets; pass them through `env` at step level, not in `run:` strings built from untrusted input (`github.event.pull_request.title` etc.).

## 12. Mutation tests (Stryker.NET)

- Install Stryker as a local tool (`dotnet-tools.json`, `dotnet tool restore`), configure it in `stryker-config.json`.
  Why: the version is pinned and the same locally and in CI.
- Run it as its own job `mutation-tests`, parallel to `unit-tests` (both `needs: build`). Stryker runs the tests itself, so it does not wait for the unit-test job.
- One matrix entry per unit test project, `fail-fast: false`.
- Take thresholds (`high`, `low`, `break`), the mode and whether the job blocks from the knowledge source; if missing, ask. **[KS]**
- On pull requests prefer incremental mode (`--since:origin/<target branch>`, needs `fetch-depth: 0`); a full run on the default branch or on a schedule.
  Why: a full mutation run is much slower than the tests.
- Upload `mutation-report.html` and `.json` as artifacts with `if: always()`; add the score to `$GITHUB_STEP_SUMMARY`.
- With a `break` threshold the job is a gate: no `continue-on-error`.
- Give the job a longer `timeout-minutes` than the other jobs.

## Manual settings

Tell the user in the report (step 7) to check: branch protection with the required status checks (job names, and for matrix jobs the expanded names), environments and required reviewers, repository secrets and variables, "Actions permissions" (allowed actions, default `GITHUB_TOKEN` permissions), package retention.
