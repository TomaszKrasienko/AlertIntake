---
name: feature-plan
description: Single entry point for feature planning and exploration. Use when the user invokes /feature-plan <prompt or feature-name>, asks to plan a feature ("zaplanuj", "zróbmy plan"), to explore a feature from the business side ("przemyślmy cel"), or how ready the code is for it ("na ile kod jest gotowy"). Orchestrates business-explore and code-explore, then writes a test-first PLAN.md to .claude/documents/<feature-name>/.
---

# feature-plan

Single orchestrator of planning and exploration (see `.claude/conventions/process.md`): business picture → code readiness → test-first implementation plan. Sub-skills (`business-explore`, `code-explore`) are internal steps run only from here; a new planning/exploration skill is added as a step below and in the `CLAUDE.md` skill diagram.

## Partial runs

- If the user asks only for part of the work (e.g. only business exploration, or only a readiness check), run the process up to that step, report its result to the user, and stop. Mention that the next step continues with `/feature-plan <feature-name>`. Output is `PLAN.md`; no production code or tests are written to the repo. Language follows `CLAUDE.md` (user's language in chat, English in `PLAN.md`).

## Process

### 1. Business exploration

- Input is either a feature prompt or an existing `<feature-name>`.
- If `.claude/documents/<feature-name>/business-exploration.md` already exists, read it and ask (`AskUserQuestion`) whether to reuse it as is or refresh it. Otherwise run the `business-explore` skill with the user's prompt (it asks its questions and writes the file).
- Do not continue until `business-exploration.md` exists and the user has answered its questions.
- **Approval gate:** after the file is written or refreshed, stop and ask the user to review it: give its path and a short summary (goal, scope in/out, key decisions, open questions), then ask (`AskUserQuestion`): **Approve** (continue to code exploration), **Request changes** (the user describes them; update the document per the `business-explore` **Updating** rules and ask again), or **Stop here**. Do not run `code-explore` or write `PLAN.md` without an explicit **Approve**. Reusing an existing document "as is" counts as approval.
- If later steps add or change business decisions in `business-exploration.md` (e.g. answers to questions raised by code exploration), show what changed and get approval again before writing `PLAN.md`.

### 2. Code exploration

- Run the `code-explore` skill for `<feature-name>`. It returns a readiness report in the conversation. It writes **no file**; do not create `code-exploration.md`.

### 3. Read the inputs and rules that shape the plan

- `.claude/documents/<feature-name>/business-exploration.md` in full (re-read it even if it was just written): Goal, Expected outcome, Success criteria, Scope, Constraints and risks, Decisions, Open questions. The plan must stay within its Scope and honor its Decisions.
- `CLAUDE.md` and every relevant file from the convention index in `.claude/conventions/` (always `testing.md`: test-first, test stack, test naming).
- `README.md` guardrails and MVP order.
- Fill any detail the snippets need (existing type names, namespaces, signatures, project paths) by reading the code yourself; do not invent names that contradict the code.

### 4. Check for an existing PLAN.md

- If `.claude/documents/<feature-name>/PLAN.md` exists, read it and ask (`AskUserQuestion`): **Update** (keep completed steps, revise the rest), **Overwrite** (new plan from scratch), or **Cancel**. Never overwrite silently.
- Completed steps come from `.claude/documents/<feature-name>/state.json` (written by `feature-implement`), if it exists. On **Update**, keep `done` steps unchanged and keep `state.json` in sync with renumbered or removed steps; on **Overwrite** with `done` steps, warn the user that built code may no longer match the plan.

### 5. Write PLAN.md

- Path: `.claude/documents/<feature-name>/PLAN.md`.
- Build the plan from the **Gaps to close** of the code exploration, ordered by dependency, and cover every **Success criterion** of the business exploration.
- **Test-first** (per `.claude/conventions/testing.md`): each step lists its unit tests first (with snippets), then the production code that makes them pass. Unit tests cover business logic; integration tests, if needed, come after the unit-tested pieces exist.
- Tests follow the test stack and naming from `testing.md`.
- File paths: use the project structure that exists in the repo. If the needed project does not exist yet, write a placeholder like `<unit test project>/XxxTests.cs` and list "where does it live" in **Open questions**; do not invent a structure.
- Code snippets: real, compilable-looking C# that fits the existing code and conventions; enough to show the shape (signatures, key logic, test cases), not every line. Mark files as `new` or `modified`.
- Every step ends with a concrete verification command (e.g. `dotnet test --filter "FullyQualifiedName~XxxTests"`).
- If the plan changes a design decision described in `README.md` (components, flow, guardrails, MVP), add a final step "Update README.md" listing what changes.
- Template:

  ````markdown
  # <Feature name>: implementation plan

  ## Overview
  - **Goal:** <from business exploration, one line>
  - **Readiness today:** <overall rating + one line from code exploration>
  - **Approach:** <2-4 bullets>

  ## Architecture

  ```mermaid
  flowchart LR
      ...
  ```

  ## Steps

  ### Step 1: <name>
  **Goal:** <what this step delivers>

  **Unit tests first** — `<test project>/XxxTests.cs` (new)
  ```csharp
  [Fact]
  public void Given_..._When_..._Then_...()
  {
      // arrange (NSubstitute), act, assert (Shouldly)
  }
  ```

  **Implementation** — `<project>/Xxx.cs` (new | modified)
  ```csharp
  public sealed class Xxx { ... }
  ```

  **Verify:** `dotnet test --filter "FullyQualifiedName~XxxTests"` green.

  ### Step 2: ...

  ## Success criteria coverage

  | Success criterion | Covered by (step / test) |
  |-------------------|--------------------------|
  | <...> | Step 1 / `Given_..._When_..._Then_...` |

  ## Risks and mitigations
  - <risk> → <mitigation>

  ## Open questions
  - <from both explorations, still unresolved>
  ````

- Keep steps small and independently verifiable (each ends with green tests).
- Respect guardrails from `README.md` and `CLAUDE.md` (e.g. in-memory singleton repository, no database without asking).

### 6. Self-check

Before wrapping up, verify and fix `PLAN.md` if any check fails:

- Every step starts with unit tests, then implementation.
- Every step has a **Verify** command.
- Every success criterion is in the coverage table, or listed in **Open questions** with the reason it cannot be covered.
- Tests use the stack and naming from `testing.md`.
- No step violates a guardrail; README update step present if design changes.

### 7. Wrap up

- Tell the user where `PLAN.md` is, the number of steps, and the first step (which unit tests come first).
- Do not implement. Starting the implementation is the user's call.
