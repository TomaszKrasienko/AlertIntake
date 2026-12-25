---
name: capture-convention
description: Use when a user message states a general rule, convention or standing preference for this project (code style, architecture, testing, framework, way of working), even if embedded in a task request or a correction of your output. Checks .claude/conventions and asks whether to add it. Not for one-off task instructions.
---

# capture-convention

Keeps `.claude/conventions/` as the project's library of good practices (framework and task related). Triggered when the user's message states a rule that should apply beyond the current task.

## Language rules

- Exception to `CLAUDE.md`: the summary and the question to the user are in **English** too (same wording as the convention file), whatever language the user's message is in.

## Conventions vs. memory

- **Conventions** (`.claude/conventions/`): rules about this project, shared with anyone working on the repo (code, architecture, tests, workflow here).
- **Memory**: personal preferences of the user that are not tied to this repo (e.g. how they like answers formatted). Do not use this skill for those, and do not save project rules to memory.
- If a rule is about this project, it goes to conventions only; never both.

## When it applies

- The user states a general rule, convention, or standing preference ("always", "never", "from now on", "zawsze", "nigdy", "od teraz", "pamiętaj żeby").
- Examples: "fix the tests, unit tests should only test business logic", "always use records for DTOs", "never call X from Y", "X ma tylko robić Y, a nie Z".
- **Trigger words are not required.** Detect rules by meaning. Typical signals:
  - A declarative sentence about how a kind of thing should be done, with no reference to the current artifact: "unit tests should only test business logic, not configuration", "testy jednostkowe mają testować tylko logikę", "X ma robić Y, a nie Z", "should/must/only/should not".
  - A **correction of your output** that explains a principle ("change the tests to unit, not integration: unit tests test only ..."). The task part is one-off, the principle behind it is the rule.
  - A rationale ("because", "bo", "żeby") attached to a request.
- Rules are often **embedded in a task request** (a task sentence followed by a general sentence). Split the message: do the task, but still run this skill for the general part.
- Run this skill **in the same turn, before starting the task**, not afterwards and not only when the user asks. Do not wait to be reminded.
- It does **not** apply to purely one-off instructions for the current task ("rename this class", "fix this test") that carry no general principle.
- Self-check before finishing a turn in which the user corrected your work: "does the correction imply a rule that should hold next time?" If yes, run the skill.
- If genuinely unsure whether a statement is a rule, prefer asking once (step 2) over staying silent; the question is cheap and "Do not add" is always available.

## Process

### 1. Check for an existing convention

- Read the convention index in `CLAUDE.md`, then search `.claude/conventions/` (Grep/Glob) for the rule's keywords and synonyms, in English and Polish.
- If `.claude/conventions/` or the `CLAUDE.md` index does not exist, there is no existing convention: go to step 2 and still ask whether to add the rule (step 3 creates the directory, file and index).
- If the rule (or one that clearly covers it) already exists: tell the user which file and entry covers it, do not ask about adding it, and continue with the original task. If the existing entry conflicts with or differs from the new rule, point out the difference and ask whether to update it.

### 2. If it does not exist: summarize and ask

- Summarize the rule in English in 1-2 sentences: what, when it applies, and why (if the user gave a reason).
- Ask with `AskUserQuestion` (in English), one question, options:
  - **Add** (Recommended): add to `.claude/conventions/<topic>.md`. Mention the target file in the description (and that it will be created if it does not exist).
  - **Add with edits**: user will adjust the wording (they type via "Other").
  - **Do not add**: apply it only in the current task.
- Choose the target file by topic (e.g. `dotnet.md`, `architecture.md`, `testing.md`, `git.md`, `process.md`). Reuse an existing file when the topic fits; create a new one otherwise.
- Testing rules are the exception: they go to the matching file in `.claude/skills/dotnet-unit-tests/conventions/` (also check there for duplicates), not to `testing.md`, which only points to them.

### 3. If the user agrees: write it

- Append to the topic file in `.claude/conventions/` using this format (English):

  ```markdown
  ## <Short rule title>

  <The rule, one or two imperative sentences.>

  **Why:** <reason, if known>
  **How to apply:** <when and where it applies, with a short example if useful>
  ```

- A new topic file starts with a `# <Topic>` heading.
- Update the convention index in `CLAUDE.md` (one line per file: link and a short description of what it covers). Create the index section if it does not exist; do not duplicate lines.
- If the convention affects the code or the documented workflow, update `README.md` per the `CLAUDE.md` rule.
- Create `.claude/conventions/` if it does not exist.
- Confirm briefly in English what was added and where.

### 4. Continue the original task

The skill is a side step. After handling the convention, carry on with whatever the user asked in the same message.
