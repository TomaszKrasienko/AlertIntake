# Human documentation template

Fill every section from the interview and sources. Replace `<...>`. Keep Mermaid valid: after writing, re-read both diagrams and check that node ids are unique and every `par` has `end`.

````markdown
# CI/CD pipeline

## 1. Overview
<one paragraph: what the pipeline does, GitLab tier, runners>

## 2. Project decisions
| Topic | Decision | Source |
| --- | --- | --- |
| Branches | <...> | interview / project_rules.md |
| Coverage | <tool, threshold, blocking?> | ... |
| Mutation tests | <projects, thresholds, mode, blocking?> | ... |
| Artifact lifetime | <...> | ... |
| NuGet source | <...> | ... |

## 3. Artifact lifecycle
```mermaid
flowchart LR
    SRC[Source + global.json] --> RESTORE[restore]
    NUGET[(NuGet cache)] <--> RESTORE
    RESTORE --> BUILD[build -c Release]
    BUILD -->|bin/obj, expire <ttl>| TESTS[unit + integration tests]
    TESTS -->|junit, cobertura, when always| COV[coverage merge]
    COV -->|coverage_report| MR[MR widgets]
    BUILD --> IMG[docker build + push :SHA]
    IMG --> SCAN[image scan]
    SCAN -->|same digest| PROMOTE[tag :latest / release]
    PROMOTE --> CLEAN[(registry cleanup policy)]
    PROMOTE --> DEPLOY[deploy]
```
<short prose: what is produced, who consumes it, when it expires>

## 4. Pipeline sequence
```mermaid
sequenceDiagram
    participant Dev as Developer
    participant GL as GitLab
    participant R as Runner
    Dev->>GL: push / open MR
    GL->>R: workflow:rules decides pipeline
    par Parallel: cheap jobs (needs: [])
        R->>R: format check
    and
        R->>R: secret scan
    and Parallel: build chain
        R->>R: restore
        R->>R: build
    end
    par Parallel: unit tests (parallel:matrix)
        R->>R: <project A>
    and
        R->>R: <project B>
    end
    R->>R: integration tests
    R->>R: mutation tests (Stryker, parallel to unit tests)
    R->>R: coverage merge
    R-->>GL: reports (JUnit, coverage)
    R->>R: image build + push + scan
    R->>R: deploy (<manual|auto>)
```
Parallel places: <list them>. Sequential: <list them and why>.

## 5. Jobs and stages
| Stage | Job | Needs | Blocking | Artifacts |
| --- | --- | --- | --- | --- |

## 6. What runs where
| Context | Jobs |
| --- | --- |
| Merge request | |
| Default branch | |
| Tag | |
| Schedule | |

## 7. Variables and secrets
<names only, never values; masked/protected status>

## 8. Open items and manual GitLab settings
<auto-cancel redundant pipelines, protected branches, registry cleanup policy, runner cache>
````
