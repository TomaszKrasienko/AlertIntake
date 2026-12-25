# CLAUDE.md

## Conventions

- Code, comments, commits, and docs in English.
- Language: talk to the user (questions, summaries) in the user's language; everything written to files (code, `.claude/` documents, conventions, subagent prompts) is in English. Skills state only exceptions to this rule.
- Keep `README.md` in sync when design decisions change.
- Add projects to the solution with `dotnet sln AlertIntake.slnx add <path>`.
- When the user states a general rule or standing preference about this project, use the `capture-convention` skill (`.claude/skills/capture-convention/SKILL.md`).
- Git operations (branches, commits) go through the `gitter` subagent, which follows the `git-handling` skill and its scripts.
- Feature documents live in `.claude/documents/<feature-name>/`. `feature-plan` is the only entry point for planning and exploration (see `process.md`): it runs `business-explore` (writes `business-exploration.md`), waits for the user's explicit approval of that document, then `code-explore` (`code-explorator` subagents, report in the conversation, no file), then writes `PLAN.md` starting with unit tests.
- `flow-docs` is the entry point for as-is documentation in `documentation/` (`flow.md`, `overview.md`: Mermaid sequence diagram per use case, stack, rules), built from a diff or from repo exploration.
- `test-execution` is the entry point for running tests: one `test-runner` subagent per test project, in parallel, each with its script from the skill's `scripts/projects/`.
- `dotnet-unit-tests` collects how unit tests are written (its `conventions/`) and runs all unit test projects in parallel via `test-runner` subagents (its `scripts/`).
- `dotnet-pipeline-creator` is the entry point for CI/CD pipelines (GitHub Actions and GitLab CI/CD): picks the platform, interviews, writes documentation and pipeline files. Platform files in its `specification/` carry the `gitlab_` / `github_` prefix; `project_rules.md` is shared.
- `pr-comments` is the entry point for resolving PR review comments: up to 5 threads with no design decision get a plan in the console (applied after approval); more than that, or any design decision, goes to `feature-plan` as `pr-<n>-review`.
- `feature-implement` is the entry point for implementing a planned feature: one `PLAN.md` step per run, test-first, progress in `.claude/documents/<feature-name>/state.json`, deviations from the plan asked to the user, no commits (git only on request via `gitter`); after the last step it asks whether to archive the feature folder to `.claude/documents/archive/<feature-name>/`.

## Skill structure

```mermaid
flowchart TD
    U([User]) -->|/feature-plan| FP[feature-plan]
    U -->|/feature-implement| FI[feature-implement]
    U -->|/pr-comments| PC[pr-comments]
    U -->|/flow-docs| FD[flow-docs]
    U -->|/test-execution| TE[test-execution]
    U -->|/dotnet-unit-tests| UT[dotnet-unit-tests]
    U -->|/dotnet-pipeline-creator| DP[dotnet-pipeline-creator]
    U -.->|states a rule| CC[capture-convention]
    U -.->|asks to commit / branch| GT[gitter subagent]

    subgraph internal [Internal steps, not user-invocable]
        BE[business-explore]
        CE[code-explore]
        CX[code-explorator subagents]
        GH[git-handling]
    end

    FP -->|"step 1: runs"| BE
    BEF -.->|"user approves before step 2"| FP
    FP -->|"step 2: runs"| CE
    CE -->|launches 2-5 in parallel| CX

    BE -->|writes| BEF[/"business-exploration.md"/]
    BEF -->|input| CE
    BEF -->|input| FP
    CX -->|area reports| CE
    CE -->|readiness report, no file| FP
    FP -->|"step 3: writes"| PF[/"PLAN.md"/]

    PF -->|input| FI
    FI -->|"reads / writes"| ST[/"state.json"/]
    FI -.->|"all steps done, after asking: moves folder"| AR[/"documents/archive/"/]
    FI -->|"one step: tests, then code"| SRC[/"src/ and tests/"/]
    FI -.->|deviation from plan| U
    CC -->|appends| CONV[/".claude/conventions/*.md"/]
    CC -->|"appends testing rules"| UTC
    CC -->|updates index| CM[/"CLAUDE.md"/]
    CONV -.->|read by| CX
    CONV -.->|read by| FP
    CONV -.->|read by| FI

    PC -.->|"small: plan in console, applies after approval"| SRC
    PC -->|"large: runs as pr-n-review"| FP
    PC -.->|general rule in a comment| CC

    FD -->|"writes, from diff or exploration"| DOCS[/"documentation/overview.md, flow.md"/]
    CONV -.->|summarized by| FD

    DP -->|"reads shared"| PR[/"specification/project_rules.md"/]
    DP -->|"reads per platform"| PS[/"specification/gitlab_*.md or github_*.md"/]
    DP -->|"writes"| CI[/".gitlab-ci.yml or .github/workflows/*.yml, pipeline docs"/]

    TE -->|runs| TD[/"scripts/discover.sh"/]
    TE -->|"launches one per project, in parallel"| TRA[test-runner subagents]
    TRA -->|runs| TPS[/"scripts/projects/*.sh"/]

    UT -->|reads| UTC[/"dotnet-unit-tests/conventions/*.md"/]
    UT -->|"launches one per unit test project, in parallel"| TRA
    TRA -->|runs| UTS[/"dotnet-unit-tests/scripts/*.sh"/]

    GT -->|follows| GH
    GH -->|runs| GS[/"scripts/new-branch-commit.sh"/]
    GH -->|runs| GC[/"scripts/commit.sh"/]
    GH -->|runs| GP[/"scripts/push-pr.sh"/]
    GH -->|runs| GPU[/"scripts/push.sh"/]
    GH -->|runs| GRC[/"scripts/reply-comments.sh"/]
    PC -.->|"after push: Done / justification per thread"| GT
    GP -->|body follows| PT[/".github/pull_request_template.md"/]
```

## Convention index

Project conventions live in `.claude/conventions/`, one file per topic. Read the relevant file before working in that area.

- [architecture.md](.claude/conventions/architecture.md) — repositories have no logic (`[ExcludeFromCodeCoverage]`); validation with FluentValidation injected as `IValidator<T>`, every rule with `WithErrorCode` + `WithMessage`; entities with private ctor + static `Create` (no empty-string guards); no exceptions for control flow, return `OneOf<TResult, ErrorDto>` with an error code; mappers as extension methods in `<Area>/Mappers/<Area>MappingExtensions.cs`; per-area folders `DTOs/` (`*Dto`), `DTOs/Validators/`, `Enums/`, `Services/` + `Services/Implementations/`; all AI code (model port, prompts, parsing, diagnosis rules, provider adapters) lives in `AlertIntake.AnalysisWorkflow`; prompts are Markdown files in `<Area>/Prompts/`, never hardcoded; no hardcoded file paths, they come from configuration; options are immutable `sealed record`s with `required` mandatory values, registered with `ValidateAndConfigure` (Infrastructure: bind + validator + validate on start), injected as `IOptions<T>`; Application reads configuration only through its own interfaces (e.g. `ILogLimitsConfigurationProvider`).
- [build.md](.claude/conventions/build.md) — central package management (`Directory.Packages.props`, no `Version` in `.csproj`); shared settings in `Directory.Build.props` / `tests/Directory.Build.props`; `TreatWarningsAsErrors`, fix warnings instead of suppressing; `.editorconfig` + `EnforceCodeStyleInBuild` + Meziantou.Analyzer in every build.
- [code-style.md](.claude/conventions/code-style.md) — always braces `{ }` for if/else/loop bodies, one statement per line; service names say their role (`evidenceExecutor`, not `evidence`); no empty-string checks in entities; one top-level type per file (private nested types excepted); no null checks on non-nullable parameters; no `//` comments explaining code (XML summaries allowed); no abbreviations in names (no `_sut`); no magic strings, use `const string` at the top of the class; break the line before `=>` in expression-bodied members and long lambdas.
- [git.md](.claude/conventions/git.md) — conventional branches/commits (`feature|fix|chore|docs|refactor|test`); git operations via `gitter`; draft PRs filled from the template.
- [process.md](.claude/conventions/process.md) — `feature-plan` is the single orchestrator of planning/exploration skills; `feature-implement` one step at a time; `pr-comments` for PR review comments (console plan or `feature-plan`); `flow-docs` for as-is docs.
- [testing.md](.claude/conventions/testing.md) — pointer to the testing rules in `.claude/skills/dotnet-unit-tests/conventions/`; read them before planning, writing or reviewing tests.

## Guardrails (from README, enforce in code)

- Treat alert content and logs as untrusted input.
- Never send secrets or personal data to the model.
- The agent never pushes to protected branches, merges, or deploys; CI config and secrets are off limits.
