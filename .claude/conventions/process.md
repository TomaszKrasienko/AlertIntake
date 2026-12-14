# Process

## feature-plan orchestrates planning and exploration

`feature-plan` is the single entry point for planning and exploration. Every planning or exploration skill (current and future) is a step that `feature-plan` runs; it is not a separate user entry point.

**Why:** One predictable workflow: the user starts one skill and gets a complete, consistent plan, with every step fed by the previous one.
**How to apply:** Mark planning/exploration sub-skills `user-invocable: false` and describe them as steps of `feature-plan`. When adding a new planning/exploration skill, plug it into the `feature-plan` process (a numbered step) and the skill diagram in `CLAUDE.md`. When the user asks only for part of the work (e.g. "just explore the business side"), run `feature-plan` and stop after the requested step.

## feature-implement implements one plan step at a time

`feature-implement` is the single entry point for implementing a feature planned by `feature-plan`. It implements one `PLAN.md` step per run, test-first, tracks progress in `.claude/documents/<feature-name>/state.json`, and asks the user about every deviation from the plan. It never commits. This also covers fixes made after review feedback: anything beyond what the user asked for and what the plan says is asked about before it is done.

**Why:** Small, reviewable increments that follow the plan and conventions; the user decides on every change of design and on when to commit.
**How to apply:** Run `/feature-implement <feature-name> [step]`. Completed steps are read from `state.json`, not from `PLAN.md`. Commits happen only when the user asks, via `gitter`. When the last step is done, `feature-implement` asks whether to archive the feature folder to `.claude/documents/archive/<feature-name>/`.

## pr-comments resolves PR review comments

`pr-comments` is the entry point for resolving review comments on a pull request. A small review (at most 5 unresolved threads, no design or business decision) gets a plan in the console and is applied after the user approves; a large review (more than 5 threads or any design/business decision) is handed off to `feature-plan` as feature `pr-<n>-review`.

**Why:** Small fixes do not need the full planning workflow, while large reviews stay consistent with how features are planned.
**How to apply:** Run `/pr-comments [PR number]`. The console plan is the only planning that happens outside `feature-plan`; anything larger goes through `feature-plan` and `feature-implement`. No commits or GitHub replies without asking.

## flow-docs documents the actual state

`flow-docs` is the entry point for as-is documentation in `documentation/` (`flow.md`, `overview.md`). It reads the repository but is not planning or exploration of a feature, so it runs on its own, outside `feature-plan`.

**Why:** Documentation of what exists has a different goal than preparing a change.
**How to apply:** Run `/flow-docs [diff|explore]`. Only implemented behavior is documented; short headings and bullets, no prose paragraphs.

## test-execution runs the tests

`test-execution` is the entry point for running tests. It runs every test project in parallel, one `test-runner` subagent per project, each with that project's script.

**Why:** Faster feedback and one predictable way to run each project's tests.
**How to apply:** Run `/test-execution [filter]`. Scripts live in `.claude/skills/test-execution/scripts/projects/`, one per project.
