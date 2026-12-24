# Pipeline patterns (GitHub Actions)

Skeletons to adapt. Names, versions and paths come from the interview; never keep placeholders in output. Pin third-party actions to a full commit SHA (resolve it; the tags below are placeholders for the version).

## Contents
- File layout
- Workflow header
- Build and unit matrix
- Mutation tests
- Format check
- Coverage job
- Image publish
- Validation

## File layout

```
.github/workflows/
├── ci.yml          # build, unit (matrix), mutation (matrix), integration, coverage, format
├── publish.yml     # image push, scan, promote (only if in scope)
└── deploy.yml      # minimal deploy (only if in scope)
```

Small repos keep everything in `ci.yml`. Extract `workflow_call` workflows only for repeated blocks.

## Workflow header

```yaml
name: CI

on:
  pull_request:
    branches: [<target branch>]

concurrency:
  group: ${{ github.workflow }}-${{ github.ref }}
  cancel-in-progress: true

permissions:
  contents: read

env:
  DOTNET_NOLOGO: "1"
  DOTNET_CLI_TELEMETRY_OPTOUT: "1"
```

## Build and unit matrix

```yaml
jobs:
  build:
    runs-on: ubuntu-latest
    timeout-minutes: 15
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          global-json-file: global.json
          cache: true
          cache-dependency-path: "**/packages.lock.json"   # drop both cache lines without lock files, use actions/cache
      - run: dotnet restore --locked-mode                   # drop the flag without packages.lock.json
      - run: dotnet build -c Release --no-restore -p:ContinuousIntegrationBuild=true -p:SourceRevisionId=${{ github.sha }} -warnaserror
      - uses: actions/upload-artifact@v4
        with:
          name: build
          path: |
            **/bin/Release/
            **/obj/
          retention-days: <D1>

  unit-tests:
    needs: build
    runs-on: ubuntu-latest
    timeout-minutes: 15
    permissions:
      contents: read
      checks: write
    strategy:
      fail-fast: false
      matrix:
        project: [<unit test project 1>, <unit test project 2>]
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          global-json-file: global.json
      - uses: actions/download-artifact@v4
        with:
          name: build
      - run: >
          dotnet test tests/${{ matrix.project }} -c Release --no-build
          --logger "trx;LogFileName=${{ matrix.project }}.trx"
          --blame-hang-timeout 5m --collect:"XPlat Code Coverage"
          --results-directory ${{ github.workspace }}/TestResults/${{ matrix.project }}
      - uses: actions/upload-artifact@v4
        if: always()
        with:
          name: test-results-${{ matrix.project }}
          path: TestResults/${{ matrix.project }}
          retention-days: <D1>
      - uses: dorny/test-reporter@v1
        if: success() || failure()
        with:
          name: ${{ matrix.project }}
          path: TestResults/${{ matrix.project }}/*.trx
          reporter: dotnet-trx

  integration-tests:
    needs: build
    runs-on: ubuntu-latest
    timeout-minutes: 20
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          global-json-file: global.json
      - uses: actions/download-artifact@v4
        with:
          name: build
      - run: dotnet test tests/<integration project> -c Release --no-build --blame-hang-timeout 10m
      # Testcontainers works on ubuntu-latest (Docker preinstalled); add service containers when B2 requires them
```

`--results-directory` must be absolute: a relative path is resolved against the test project directory, so the report steps would find no TRX files.

Give every step a `name:`; for matrix jobs include the project, e.g. `Execute unit-tests for ${{ matrix.project }}`.

Artifact paths are relative to the workspace, so the download restores `bin/obj` where they were. If the artifact root differs, set `path:` on `download-artifact` explicitly.

## Mutation tests

Parallel to `unit-tests`. Uses a local tool (`dotnet-tools.json`).

```yaml
  mutation-tests:
    needs: build
    runs-on: ubuntu-latest
    timeout-minutes: 45
    strategy:
      fail-fast: false
      matrix:
        project: [<unit test project 1>, <unit test project 2>]
    steps:
      - uses: actions/checkout@v4
        with:
          fetch-depth: 0                    # needed by --since
      - uses: actions/setup-dotnet@v4
        with:
          global-json-file: global.json
      - run: dotnet tool restore
      - name: Run Stryker.NET
        working-directory: tests/${{ matrix.project }}
        run: >
          dotnet dotnet-stryker
          --config-file ${{ github.workspace }}/stryker-config.json
          --since:origin/${{ github.base_ref }}
          --output ${{ github.workspace }}/StrykerOutput/${{ matrix.project }}
      - run: cat StrykerOutput/${{ matrix.project }}/reports/*.md >> "$GITHUB_STEP_SUMMARY"
        if: always()
      - uses: actions/upload-artifact@v4
        if: always()
        with:
          name: mutation-${{ matrix.project }}
          path: StrykerOutput/${{ matrix.project }}
          retention-days: <D1>
```

Incremental mode is shown for pull requests. Add a `push`-triggered job without `--since` for the default branch when B6 asks for a full run there. Set `break` in `stryker-config.json` (`thresholds`). Reporters in Stryker 5.x are `html`, `json`, `markdown`; the Markdown report lands in `<output>/reports/mutation-report.md`. Run Stryker from the test project directory (`working-directory`) with `--config-file` pointing to the root `stryker-config.json`; verify names with `dotnet dotnet-stryker --help` if the version changes.

## Format check

```yaml
  format:
    runs-on: ubuntu-latest
    continue-on-error: true          # project rule: informational only
    timeout-minutes: 10
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          global-json-file: global.json
      - run: dotnet format whitespace --verify-no-changes
```

No `needs`, so it starts immediately. A secret scan job (if C3 asks for one) has the same shape and no `continue-on-error`.

## Coverage job

Own job, so it shows as a separate row.

```yaml
  coverage:
    needs: unit-tests
    if: success() || failure()
    runs-on: ubuntu-latest
    timeout-minutes: 10
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          global-json-file: global.json
      - uses: actions/download-artifact@v4
        with:
          pattern: test-results-*
          path: TestResults
      - run: dotnet tool restore
      - run: dotnet tool run reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"Cobertura;MarkdownSummaryGithub"
      - run: cat coverage/SummaryGithub.md >> "$GITHUB_STEP_SUMMARY"
      - uses: actions/upload-artifact@v4
        with:
          name: coverage
          path: coverage
          retention-days: <D1>
```

If B3 sets a blocking threshold, fail this job when below it.

## Image publish

```yaml
# publish.yml
on:
  push:
    branches: [<default branch>]
jobs:
  image-push:
    runs-on: ubuntu-latest
    permissions:
      contents: read
      packages: write
    steps:
      - uses: actions/checkout@v4
      - uses: docker/login-action@v3
        with:
          registry: ghcr.io
          username: ${{ github.actor }}
          password: ${{ secrets.GITHUB_TOKEN }}
      - uses: docker/build-push-action@v6
        with:
          context: .
          push: true
          tags: ghcr.io/${{ github.repository }}:${{ github.sha }}
# then: scan job on the SHA tag, then a promote job that adds :latest to the same digest
```

Publish runs only after the CI gates passed on the same commit (a `workflow_run` trigger or a required check on the PR before merge).

## Validation

If `actionlint` is available run `actionlint`; otherwise run `python3 -c "import yaml,sys; [yaml.safe_load(open(f)) for f in sys.argv[1:]]" <files>` and re-read the files for `needs` typos and matrix names used in `${{ }}` expressions.
