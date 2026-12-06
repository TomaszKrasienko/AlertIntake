---
name: business-explore
description: Step 1 of feature-plan (run only by feature-plan, never directly). Business exploration of a feature, focused on goal and end result, not implementation. Asks clarifying questions and writes .claude/documents/<feature-name>/business-exploration.md (bullets + Mermaid). If the user asks for business exploration, run feature-plan instead.
user-invocable: false
---

# business-explore

Step 1 of `feature-plan` (see `.claude/conventions/process.md`). Turns a rough feature idea into a clear business picture: why it exists, who it serves, and what "done" looks like. Output is a document, not code. Language follows `CLAUDE.md` (user's language in chat, English in the document).

## Focus

- Stay on **goal and outcome**: problem, value, actors, expected result, success criteria, scope, business flow, risks.
- Do **not** design the implementation: no classes, endpoints, schemas, libraries or code. If a technical detail matters to the business (e.g. "must work without a database for now"), record it as a constraint, not as a design.
- Read `README.md` and `CLAUDE.md` first for project context, so you do not ask about things already decided there.
- List `.claude/documents/` and skim the other features' `business-exploration.md` (Goal and Scope). If the idea overlaps an existing feature, tell the user and ask whether to extend that feature or keep a separate one.

## Process

### 1. Understand the prompt

- Restate the idea to yourself: what is being asked for, what is already clear, what is missing or ambiguous.
- Propose a `<feature-name>` in kebab-case (short, e.g. `alert-deduplication`). If `.claude/documents/<feature-name>/` already exists, read its files and treat this as an update (see step 3, **Updating**).

### 2. Ask questions

- Ask with `AskUserQuestion`: up to 4 questions in a call, each with 2-4 concrete options (mark the one you recommend with "(Recommended)" and put it first). The user can always answer via "Other".
- Ask only what changes the outcome. Good areas:
  - **Goal:** what problem it solves, why now.
  - **Actors:** who triggers it, who benefits, who is affected.
  - **Outcome:** what the end result looks like; how we know it works (success criteria).
  - **Scope:** what is in the first version and what is explicitly out.
  - **Constraints and risks:** what must not happen, dependencies, edge cases with business impact.
- Include the proposed `<feature-name>` as one of the questions if it is not obvious.
- If answers open new important gaps, ask one more round (at most 2 rounds in total). Anything still unclear goes to **Open questions**, do not keep asking.

### 3. Write the document

- Path: `.claude/documents/<feature-name>/business-exploration.md` (create directories as needed).
- Format: mostly bullet points and Mermaid diagrams; short sentences, no long prose. At least one Mermaid diagram (business flow); add more (actors, states, sequence) only when they add clarity.
- Template:

  ````markdown
  # <Feature name>: business exploration

  ## Context
  - <Original idea, summarized in 1-3 bullets>

  ## Goal
  - <Problem being solved>
  - <Why it matters / value>

  ## Actors
  - **<Actor>:** <role in this feature>

  ## Expected outcome
  - <What the end result looks like>

  ## Success criteria
  - <Observable, checkable criteria>

  ## Scope
  - **In:** <...>
  - **Out:** <...>

  ## Business flow

  ```mermaid
  flowchart LR
      A[...] --> B[...]
  ```

  ## Constraints and risks
  - <Constraint or risk>: <impact>

  ## Decisions
  - <Question> → <answer chosen by the user>

  ## Open questions
  - <What is still unclear>
  ````

- Omit a section only if it is truly empty; prefer "None identified" in **Constraints and risks** and **Open questions**.
- Record every answer the user gave in **Decisions**, so the reasoning is traceable.
- **Updating** an existing document: keep all existing **Decisions** and append new ones (if a new answer replaces an old one, mark the old one `~~superseded~~` with a pointer to the new one). Revise other sections in place. Add a bullet to **Context** summarizing what changed and why.

### 4. Wrap up

- Hand control back to `feature-plan` with the `<feature-name>` and file path; no summary to the user here (`feature-plan` reports at the end).
- Do not start implementing.
