# Process

## feature-plan orchestrates planning and exploration

`feature-plan` is the single entry point for planning and exploration. Every planning or exploration skill (current and future) is a step that `feature-plan` runs; it is not a separate user entry point.

**Why:** One predictable workflow: the user starts one skill and gets a complete, consistent plan, with every step fed by the previous one.
**How to apply:** Mark planning/exploration sub-skills `user-invocable: false` and describe them as steps of `feature-plan`. When adding a new planning/exploration skill, plug it into the `feature-plan` process (a numbered step) and the skill diagram in `CLAUDE.md`. When the user asks only for part of the work (e.g. "just explore the business side"), run `feature-plan` and stop after the requested step.
