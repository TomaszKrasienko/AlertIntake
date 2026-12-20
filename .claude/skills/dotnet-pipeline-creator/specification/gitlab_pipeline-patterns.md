# Pipeline patterns

Skeletons to adapt. Names, images and paths come from the interview; never keep placeholders in output.

## Contents
- File layout
- .gitlab-ci.yml
- Hidden templates and unit matrix
- Cheap jobs and informational format check
- Coverage job
- Mutation tests
- Image publish

## File layout

```
.gitlab-ci.yml
.gitlab/pipelines/
├── build.yml      # restore, build
├── test.yml       # unit (matrix), mutation (matrix), integration, coverage
├── quality.yml    # format, secret scan, static analysis
├── package.yml    # image push, scan, promote
└── deploy.yml     # minimal deploy, only if in scope
```

## .gitlab-ci.yml

```yaml
stages: [build, test, quality, package, deploy]

workflow:
  rules:
    - if: $CI_PIPELINE_SOURCE == "merge_request_event"
    - if: $CI_COMMIT_BRANCH && $CI_OPEN_MERGE_REQUESTS
      when: never
    - if: $CI_COMMIT_BRANCH == $CI_DEFAULT_BRANCH
    - if: $CI_COMMIT_TAG

variables:
  DOTNET_NOLOGO: "1"
  DOTNET_CLI_TELEMETRY_OPTOUT: "1"
  NUGET_PACKAGES: $CI_PROJECT_DIR/.nuget

default:
  interruptible: true
  timeout: 15m
  retry:
    max: 1
    when: [runner_system_failure, stuck_or_timeout_failure, api_failure]

include:
  - local: .gitlab/pipelines/build.yml
  - local: .gitlab/pipelines/test.yml
  - local: .gitlab/pipelines/quality.yml
  - local: .gitlab/pipelines/package.yml
```

## Hidden templates and unit matrix

```yaml
.dotnet:
  image: mcr.microsoft.com/dotnet/sdk:<version from global.json>

restore:
  extends: .dotnet
  stage: build
  script: dotnet restore --locked-mode   # drop the flag without packages.lock.json
  cache:
    key: { files: [Directory.Packages.props] }
    paths: [.nuget]
    policy: pull-push

build:
  extends: .dotnet
  stage: build
  needs: [restore]
  script: dotnet build -c Release --no-restore -p:ContinuousIntegrationBuild=true -p:SourceRevisionId=$CI_COMMIT_SHA
  cache: { key: { files: [Directory.Packages.props] }, paths: [.nuget], policy: pull }
  artifacts:
    paths: ['**/bin/Release/', '**/obj/']
    expire_in: <D1>

unit-tests:
  extends: .dotnet
  stage: test
  needs: [build]
  parallel:
    matrix:
      - PROJECT: [<unit test project 1>, <unit test project 2>]
  script: >
    dotnet test $PROJECT -c Release --no-build
    --logger "junit;LogFilePath=$CI_PROJECT_DIR/reports/$PROJECT.xml"
    --blame-hang-timeout 5m --collect:"XPlat Code Coverage"
  artifacts:
    when: always
    expire_in: <D1>
    paths: [reports/, '**/TestResults/']
    reports: { junit: reports/*.xml }

integration-tests:
  extends: .dotnet
  stage: test
  needs: [build]
  script: dotnet test <integration project> -c Release --no-build --blame-hang-timeout 10m
  # add DinD service here when B2 requires it
```

## Cheap jobs and informational format check

```yaml
format:
  extends: .dotnet
  stage: quality
  needs: []
  allow_failure: true          # project rule: informational only
  script: dotnet format whitespace --verify-no-changes

secret-detection:
  stage: quality
  needs: []
  # gate: no allow_failure
```

## Coverage job

Own job, so it shows as a separate row. Only this job declares `coverage:`.

```yaml
coverage:
  extends: .dotnet
  stage: test
  needs: [unit-tests]
  script:
    - dotnet tool run reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"Cobertura;TextSummary"
  coverage: '/Line coverage:\s*(\d+(?:\.\d+)?)%/'
  artifacts:
    when: always
    expire_in: <D1>
    reports:
      coverage_report: { coverage_format: cobertura, path: coverage/Cobertura.xml }
```

If B3 sets a blocking threshold, fail this job when below it.

## Mutation tests

Parallel to `unit-tests`. Uses a local tool (`dotnet-tools.json`).

```yaml
mutation-tests:
  extends: .dotnet
  stage: test
  needs: [build]
  timeout: 45m
  parallel:
    matrix:
      - PROJECT: [<unit test project 1>, <unit test project 2>]
  script:
    - dotnet tool restore
    - dotnet stryker --test-project $PROJECT --since:$CI_MERGE_REQUEST_TARGET_BRANCH_NAME --reporter html --reporter json --output $CI_PROJECT_DIR/mutation/$PROJECT
  rules:
    - if: $CI_PIPELINE_SOURCE == "merge_request_event"
  artifacts:
    when: always
    expire_in: <D1>
    paths: [mutation/]
```

Incremental mode is shown for merge requests; add a second job without `--since` for the default branch when B6 asks for a full run there. Set `break` in `stryker-config.json` (`thresholds`). Set `GIT_DEPTH: 0` for this job when `--since` is used.

## Image publish

```yaml
image-push:
  stage: package
  needs: [unit-tests, mutation-tests, integration-tests, secret-detection]
  rules:
    - if: $CI_COMMIT_BRANCH == $CI_DEFAULT_BRANCH
  script:
    - echo "$CI_REGISTRY_PASSWORD" | docker login -u "$CI_REGISTRY_USER" --password-stdin "$CI_REGISTRY"
    - docker build -t "$CI_REGISTRY_IMAGE:$CI_COMMIT_SHA" .
    - docker push "$CI_REGISTRY_IMAGE:$CI_COMMIT_SHA"
# then: scan job on the SHA tag, then a promote job that adds :latest to the same digest
```
