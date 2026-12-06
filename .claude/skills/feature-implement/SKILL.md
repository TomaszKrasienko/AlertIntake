---
name: feature-implement
description: Single entry point for implementing a planned feature. Use when the user invokes /feature-implement <feature-name> [step], or asks to start or continue implementing a feature that has a PLAN.md ("zacznijmy implementację", "zaimplementuj krok 2", "kontynuuj implementację"). Implements one PLAN.md step at a time, test-first, following .claude/conventions, and tracks progress in .claude/documents/<feature-name>/state.json. Does not commit.
---

# feature-implement

Implements a feature from its `PLAN.md` (written by `feature-plan`), **one step per run**, test-first. Language follows `CLAUDE.md` (user's language in chat; code, comments and `state.json` in English).

## Inputs

- `<feature-name>` (required) and optional step number. Without a step number, take the first step that is not `done` in `state.json`.
- Stop and point the user to `/feature-plan <feature-name>` if `.claude/documents/<feature-name>/PLAN.md` does not exist. If the feature exists only under `.claude/documents/archive/`, tell the user it is archived and ask before doing anything.

## Rules

- **Follow the plan.** Any deviation from `PLAN.md` is a question to the user (`AskUserQuestion`), never a silent change. Deviations include: a snippet that does not compile as written, a missing or extra file/type/package, a changed signature, name or test, a test that cannot be written as planned, a package version that differs, or a need the plan did not foresee. Ask before writing the deviating code; offer the concrete alternatives (recommended first). After the answer, record it in `state.json` (`deviations`) and update `PLAN.md` so it matches what is built.
- **Follow the conventions.** Read every file in `.claude/conventions/` before writing code; they override snippet details that contradict them (still ask if the plan and a convention disagree).
- **No commits.** Do not commit, branch or push. Git operations happen only when the user asks, via the `gitter` subagent (see `git.md`).
- **Stay in scope.** Only the selected step; do not start the next step, refactor unrelated code or fix unrelated issues (mention them instead).
- **Guardrails** from `README.md` and `CLAUDE.md` apply (untrusted input, no secrets, no CI config changes).
- New general rules stated by the user during implementation go through `capture-convention`.

## Process

### 1. Load context

- Read `PLAN.md`, `business-exploration.md`, `state.json` (if present), all `.claude/conventions/*.md`, and the existing code the step touches.
- If `state.json` does not exist, create it (see **State file**) with every plan step as `pending`.
- If `state.json` and `PLAN.md` disagree (step missing, renamed, plan changed after a step was done), ask the user how to reconcile before continuing.
- Select the step. If it depends on an earlier step that is not `done`, ask whether to do the earlier one first.
- Mark the step `in_progress` (with `startedAt`).

### 2. Tests first (red)

- Write the step's tests exactly as planned (names, AAA, `#region Arrange`, stack from `testing.md`). Steps without tests (per conventions, e.g. repositories) skip to step 3.
- Add only the production types needed for the tests to compile (empty or `throw new NotImplementedException()` bodies are fine at this point).
- Run the step's **Verify** test command. Expect failures caused by missing behavior; record the red run in `state.json` (`verification.red`). If tests pass before the implementation, or fail for another reason (compile error, wrong setup), stop and ask.

### 3. Implementation (green)

- Write the production code from the plan.
- Run the step's **Verify** command until green; then `dotnet build AlertIntake.slnx` and `dotnet test AlertIntake.slnx` to make sure nothing else broke.
- If something is green only after a deviation from the plan, that deviation must have been asked about (see **Rules**).

### 4. Finish the step

- Update `state.json`: step `done`, `completedAt`, files created/modified, verification results, deviations.
- Report to the user (in their language): what was built, test results (counts), deviations and their decisions, anything noticed but left out of scope, and the next step. Note that nothing was committed.
- Stop. Do not continue with the next step until the user asks.

### 5. Archive a finished feature

- Only when **every** step in `state.json` is `done` (i.e. right after the last step).
- Ask the user (`AskUserQuestion`): **Archive now** (move `.claude/documents/<feature-name>/` to `.claude/documents/archive/<feature-name>/`) or **Not yet** (keep it in place, e.g. until the PR is merged).
- On **Archive now**: if `.claude/documents/archive/<feature-name>/` already exists, ask before overwriting. Move the folder (plain `mv`, no git commands; the user commits when they choose), add `"archivedAt"` to `state.json`, and confirm the new path.
- Archived features are history: `feature-plan` and `feature-implement` do not pick them up unless the user names the archive path explicitly.

## State file

Path: `.claude/documents/<feature-name>/state.json`. Keep it valid JSON, English, updated after every status change.

```json
{
  "feature": "alert-intake",
  "plan": "PLAN.md",
  "updatedAt": "2026-12-06T12:00:00Z",
  "steps": [
    {
      "number": 1,
      "title": "Input model and FluentValidation validators",
      "status": "done",
      "startedAt": "2026-12-06T11:00:00Z",
      "completedAt": "2026-12-06T11:40:00Z",
      "files": {
        "created": ["src/Core/AlertIntake.Application/Alerts/IncomingAlert.cs"],
        "modified": ["src/Core/AlertIntake.Application/AlertIntake.Application.csproj"]
      },
      "verification": {
        "red": "dotnet test --filter \"...\": 10 failed",
        "green": "dotnet test --filter \"...\": 10 passed",
        "solution": "dotnet test AlertIntake.slnx: 10 passed"
      },
      "deviations": [
        { "description": "FluentValidation 12.1.0 instead of 12.x placeholder", "decision": "approved by user" }
      ],
      "notes": []
    },
    { "number": 2, "title": "Incident entity and in-memory repository", "status": "pending" }
  ]
}
```

- `status`: `pending` | `in_progress` | `blocked` (waiting for a user decision; add the question to `notes`) | `done`.
- Only fields that apply; `pending` steps need just `number`, `title`, `status`.
