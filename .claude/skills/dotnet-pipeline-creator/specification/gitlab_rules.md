# GitLab + .NET pipeline rules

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
- 11. Variables and tokens
- 12. Mutation tests (Stryker.NET)
- Manual settings

## Dictionary

- **Knowledge source (KS):** this `specification/` folder, or an existing `.gitlab-ci.yml` and the files it includes (`.gitlab/pipelines/*`).
- **Gate:** a job whose failure must stop the pipeline (build, tests, scans). A gate never has `allow_failure`.
- **[KS]:** the value must come from a knowledge source. If it is missing, ask the user in the interview; never invent it.

## Knowledge-source items (index)

| Item | Used in |
| --- | --- |
| Built branches (e.g. `main`, `develop`) | 1 |
| NuGet package source | 1 |
| Runner type and whether distributed cache (S3/MinIO) exists | 3 |
| Coverage calculation method, threshold, blocking or not | 6 |
| Static analysis tool (SonarQube or none) | 7 |
| GitLab tier (Free / Premium / Ultimate) | 7 |
| Artifact lifetime per artifact type | 8 |
| Mutation testing: projects, thresholds, incremental or full, blocking or not | 12 |

## 1. Structure and reuse

- Build only on the branches named in the project docs. **[KS]**
  Why: other branches waste runner time.
- Take the NuGet package source from the knowledge source. **[KS]**
- Keep shared values (`DOCKER_VERSION`, `NUGET_PACKAGES`) in global `variables`.
  Why: one change, effect everywhere.
- Reuse with `extends` on hidden jobs (e.g. `.dotnet-test`) and share script fragments with `!reference [.job, script]`.
  Why: YAML anchors work only inside one file and do not cross `include:`. Use an anchor only as an exception.
- Unit tests: one hidden template plus `parallel:matrix`, one entry per unit test project. Jobs run in parallel and each failure shows separately in the MR.
  Why: no copied jobs. Cost: every job pays container start and artifact download, so with many tiny projects (more than ~8) mention in the docs that one job may be faster.
- Integration tests: a separate job, never part of the unit matrix.
  Why: different dependencies, rules and duration.

## 2. Build (.NET)

- Take the SDK version from `global.json` and use the matching SDK image.
- Pass `-p:ContinuousIntegrationBuild=true` (deterministic build, normalized PDB paths), `-p:Version=...`, `-p:SourceRevisionId=$CI_COMMIT_SHA`.
- Set `GIT_DEPTH: 0` when versioning comes from git (GitVersion, MinVer, Nerdbank).
  Why: the default shallow clone drops tags.
- Set `DOTNET_NOLOGO=1` and `DOTNET_CLI_TELEMETRY_OPTOUT=1`.
- Recommend `TreatWarningsAsErrors` and `EnforceCodeStyleInBuild` in `Directory.Build.props`.
  Why: quality enforced in the build is cheaper than a separate job.

## 3. Restore and cache

- Run `dotnet restore` as a separate step.
  Why: package problems give clearer errors.
- Add `--locked-mode` when a `packages.lock.json` exists.
- The NuGet cache belongs to the restore/build job. Key it with `cache:key:files` on `Directory.Packages.props` or the lock file. Use `policy: pull-push` only in restore/build and `pull` elsewhere.
- Treat cache as best-effort; only artifacts guarantee hand-over between jobs.
- On Kubernetes runners (e.g. K3s) without distributed cache (S3/MinIO) the cache does not work between pods. Ask whether it exists. **[KS]**

## 4. Fail fast and gates

- Make tests depend on build. Make tests and scans block publish and deploy.
- Give cheap jobs (format, secret scan) `needs: []` so they start immediately.
- Set `interruptible: true` on CI jobs and tell the user to enable "Auto-cancel redundant pipelines" in project settings.
  Why: a newer commit cancels the obsolete pipeline and frees runners.
- Never put `allow_failure` on a gate.
- Project exception: a `dotnet format` check is informational, does not block later steps and may use `allow_failure: true`.

## 5. Tests

- Run unit and integration tests separately.
- Publish results as JUnit XML (`artifacts:reports:junit`) with `artifacts:when: always`.
  Why: results appear in the MR UI and reports exist even after failed tests.
- Add `--blame-hang-timeout`.
  Why: a hung test leaves a dump instead of a silent job timeout.

## 6. Coverage

- Take the calculation method, the threshold and whether it blocks from the knowledge source; if missing, ask. **[KS]**
- Know the two independent GitLab mechanisms: `coverage:` with a regex (percent in MR and badge) and `artifacts:reports:coverage_report` with `coverage_format: cobertura` (line annotations in the diff).
- Merge reports with ReportGenerator in one job and let only that job declare `coverage:`.
  Why: with several jobs that declare `coverage:`, GitLab shows their average, not the whole-project coverage.
- Run coverage as its own step/job so it shows as a separate row (project rule).

## 7. Code quality and formatting

- Code Quality widget needs `artifacts:reports:codequality` in CodeClimate JSON. .NET does not produce it; the path is Roslyn analyzers -> SARIF (`-p:ErrorLog=...`) -> converter.
- If the company has SonarQube, use it. **[KS]**
- Simpler default: `dotnet format --verify-no-changes` plus analyzers in the build with warnings-as-errors. The signal is a red job, without a widget.
- Remember that `dotnet format` in style/analyzers mode needs restore (so even with `needs: []` it needs the NuGet cache), while `dotnet format whitespace` does not.
- Which report widgets appear depends on the GitLab tier. **[KS]**

## 8. Artifacts and build-once

- Build once: the build job publishes `bin/obj` and tests run with `--no-build`.
  Why: without the flag MSBuild usually recompiles, because a fresh checkout changes file timestamps.
- Conditions for `--no-build` to work without failing or doing a hidden restore: the same `-c Release` in build and tests; the same SDK image; the same `CI_PROJECT_DIR` in all jobs (`obj/` holds absolute paths).
- Use `needs: []` for jobs that need no artifacts (lint, secret scan).
  Why: by default a job downloads artifacts of all earlier stages.
- Measure whether it pays off: on a small solution uploading and downloading `bin/obj` can take longer than compiling. Say so in the docs.
- Set artifact lifetime (`expire_in`) per artifact type from the knowledge source; if missing, agree it with the user. **[KS]**
- Never pass a Docker image as a `.tar`. Push it with tag `$CI_COMMIT_SHA`, scan it, and promote the same digest.
- A multi-stage Dockerfile with `dotnet publish` compiles a second time and breaks build-once. Prefer a Dockerfile that copies the published output; if the user keeps multi-stage, record it as a conscious exception.

## 9. Delivery (images)

- Tag every image twice: `$CI_COMMIT_SHA` (full history) and `latest` (convenience, mutable).
- Add a registry cleanup policy note to the docs.
  Why: SHA tags accumulate indefinitely.
- Keep deploy minimal: manual or protected-branch job after all gates.

## 10. Workflow and triggers

- Always define `workflow:rules`.
  Why: without them a push to a branch with an open MR starts two pipelines (branch and MR).
- Document a "what runs where" matrix for MR, default branch, tag and, if used, schedule.
- Use `retry` only for infrastructure failures (`runner_system_failure`, `stuck_or_timeout_failure`, `api_failure`), never for failing tests.
  Why: retrying tests masks flaky tests.
- Set `timeout` per job.
- In a monorepo use `rules:changes` so a job runs only when its paths changed.

## 11. Variables and tokens

- Registry login: `CI_JOB_TOKEN` / `CI_REGISTRY_PASSWORD` instead of a PAT, with `--password-stdin`.
  Why: the password does not appear in process logs.
- Cloud (Azure): OIDC through `id_tokens` instead of stored secrets.
- Make variables masked and protected. Protected variables are unavailable in pipelines from unprotected branches, which matters if publish runs in an MR.

## 12. Mutation tests (Stryker.NET)

- Install Stryker as a local tool (`dotnet-tools.json`, `dotnet tool restore`), configure it in `stryker-config.json`.
  Why: the version is pinned and the same locally and in CI.
- Run it as its own job `mutation-tests`, parallel to `unit-tests` (both `needs: [build]`). Stryker runs the tests itself, so it does not wait for the unit-test job.
- One matrix entry per unit test project, same as unit tests.
- Take thresholds (`high`, `low`, `break`), the mode and whether the job blocks from the knowledge source; if missing, ask. **[KS]**
- On merge requests prefer incremental mode (`--since:<target branch>`, needs `GIT_DEPTH: 0` or a fetch of the target branch); a full run on the default branch or on a schedule.
  Why: a full mutation run is much slower than the tests.
- Publish `mutation-report.html` and `mutation-report.json` as artifacts with `when: always`.
- With a `break` threshold the job is a gate: no `allow_failure`.
- Give the job a longer `timeout` than the other jobs.

## Manual settings

Tell the user in the report (step 7) to check: protected branches, masked and protected variables, "Auto-cancel redundant pipelines", registry cleanup policy, runner cache.
