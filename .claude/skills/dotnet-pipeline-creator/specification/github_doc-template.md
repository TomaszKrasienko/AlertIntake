# Human documentation template

Fill every section from the interview and sources. Replace `<...>`. Keep Mermaid valid: after writing, re-read both diagrams and check that node ids are unique and every `par` has `end`.

````markdown
# CI/CD pipeline

## 1. Overview
<one paragraph: what the pipeline does, repository plan, runners>

## 2. Project decisions
| Topic | Decision | Source |
| --- | --- | --- |
| Branches | <...> | interview / project_rules.md |
| Coverage | <tool, threshold, blocking?> | ... |
| Mutation tests | <projects, thresholds, mode, blocking?> | ... |
| Artifact retention | <...> | ... |
| NuGet source | <...> | ... |

## 3. Artifact lifecycle
```mermaid
flowchart LR
    SRC[Source + global.json] --> RESTORE[restore]
    NUGET[(NuGet cache)] <--> RESTORE
    RESTORE --> BUILD[build -c Release]
    BUILD -->|bin/obj, retention <days>| TESTS[unit + integration tests]
    TESTS -->|TRX, cobertura, if always| COV[coverage merge]
    COV -->|job summary| PR[PR checks]
    BUILD --> IMG[docker build + push :SHA]
    IMG --> SCAN[image scan]
    SCAN -->|same digest| PROMOTE[tag :latest / release]
    PROMOTE --> CLEAN[(package cleanup)]
    PROMOTE --> DEPLOY[deploy]
```
<short prose: what is produced, who consumes it, when it expires>

## 4. Pipeline sequence
```mermaid
sequenceDiagram
    participant Dev as Developer
    participant GH as GitHub
    participant R as Runner
    Dev->>GH: push / open PR
    GH->>R: on: triggers start the workflow
    par Parallel: cheap jobs (no needs)
        R->>R: format check
    and
        R->>R: secret scan
    and Parallel: build chain
        R->>R: restore
        R->>R: build
    end
    par Parallel: unit tests (strategy.matrix)
        R->>R: <project A>
    and
        R->>R: <project B>
    end
    R->>R: integration tests
    R->>R: mutation tests (Stryker, parallel to unit tests)
    R->>R: coverage merge
    R-->>GH: checks and summaries (TRX, coverage)
    R->>R: image build + push + scan
    R->>R: deploy (<manual|auto>)
```
Parallel places: <list them>. Sequential: <list them and why>.

## 5. Jobs and stages
| Job | Needs | Blocking | Artifacts |
| --- | --- | --- | --- |

## 6. What runs where
| Context | Jobs |
| --- | --- |
| Pull request | |
| Default branch | |
| Tag | |
| Schedule | |

## 7. Variables and secrets
<names only, never values; environment/repository scope>

## 8. Open items and manual GitHub settings
<branch protection and required checks, environments, repository secrets, Actions permissions, package retention>
````
