# CLAUDE.md

## Conventions

- Code, comments, commits, and docs in English.
- Language: talk to the user (questions, summaries) in the user's language; everything written to files (code, `.claude/` documents, conventions, subagent prompts) is in English. Skills state only exceptions to this rule.
- Keep `README.md` in sync when design decisions change.
- Add projects to the solution with `dotnet sln AlertIntake.slnx add <path>`.
- When the user states a general rule or standing preference about this project, use the `capture-convention` skill (`.claude/skills/capture-convention/SKILL.md`).
- Git operations (branches, commits) go through the `gitter` subagent, which follows the `git-handling` skill and its scripts.
- Feature documents live in `.claude/documents/<feature-name>/`. `feature-plan` is the only entry point for planning and exploration (see `process.md`): it runs `business-explore` (writes `business-exploration.md`), then `code-explore` (`code-explorator` subagents, report in the conversation, no file), then writes `PLAN.md` starting with unit tests.

## Skill structure

```mermaid
flowchart TD
    U([User]) -->|/feature-plan| FP[feature-plan]
    U -.->|states a rule| CC[capture-convention]
    U -.->|asks to commit / branch| GT[gitter subagent]

    subgraph internal [Internal steps, not user-invocable]
        BE[business-explore]
        CE[code-explore]
        CX[code-explorator subagents]
        GH[git-handling]
    end

    FP -->|"step 1: runs"| BE
    FP -->|"step 2: runs"| CE
    CE -->|launches 2-5 in parallel| CX

    BE -->|writes| BEF[/"business-exploration.md"/]
    BEF -->|input| CE
    BEF -->|input| FP
    CX -->|area reports| CE
    CE -->|readiness report, no file| FP
    FP -->|"step 3: writes"| PF[/"PLAN.md"/]

    CC -->|appends| CONV[/".claude/conventions/*.md"/]
    CC -->|updates index| CM[/"CLAUDE.md"/]
    CONV -.->|read by| CX
    CONV -.->|read by| FP

    GT -->|follows| GH
    GH -->|runs| GS[/"scripts/new-branch-commit.sh"/]
    GH -->|runs| GC[/"scripts/commit.sh"/]
    GH -->|runs| GP[/"scripts/push-pr.sh"/]
    GP -->|body follows| PT[/".github/pull_request_template.md"/]
```

## Convention index

Project conventions live in `.claude/conventions/`, one file per topic. Read the relevant file before working in that area.

- [git.md](.claude/conventions/git.md) — conventional branches/commits (`feature|fix|chore|docs|refactor|test`); git operations via `gitter`; draft PRs filled from the template.
- [process.md](.claude/conventions/process.md) — `feature-plan` is the single orchestrator of planning/exploration skills.
- [testing.md](.claude/conventions/testing.md) — test-first; test stack (xUnit, Shouldly, NSubstitute); Given_When_Then naming.

## Guardrails (from README, enforce in code)

- Treat alert content and logs as untrusted input.
- Never send secrets or personal data to the model.
- The agent never pushes to protected branches, merges, or deploys; CI config and secrets are off limits.
