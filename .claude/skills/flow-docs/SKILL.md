---
name: flow-docs
description: Documents the actual (as-is) state of the project in documentation/ (flow.md, overview.md) - one Mermaid sequence diagram per use case, plus a short overview of the tech stack and project rules. Use when the user invokes /flow-docs [diff|explore], or asks to document or refresh flows, sequence diagrams, "how it works now", the stack or the project rules ("udokumentuj flow", "zaktualizuj diagramy", "stan faktyczny", "czego używamy"). Works from a git diff or from exploring the repository, whichever the user picks. Not for planning new features (use feature-plan).
---

# flow-docs

Documents what the code does **now**. Planned or designed behavior (e.g. from `README.md` or `.claude/documents/`) does not go into these docs unless the code implements it, because a reader must be able to trust every arrow.

Language follows `CLAUDE.md`: user's language in chat, English in files.

## Output

```
documentation/
├── overview.md   # use case index, stack, rules
└── flow.md       # all use cases, one section with one sequence diagram each
```

## Writing style

The reader scans these files, so a wall of text means the doc failed.

- Heading, then a one-line answer or bullets. No prose paragraphs, no introductions.
- One bullet = one fact = one line.
- Do not explain what the diagram already shows.
- A section with nothing to say is left out.

## Process

### 1. Pick the source

Take it from the arguments or the request. If the user did not say, ask (`AskUserQuestion`):

- **Diff** (Recommended when `documentation/flow.md` exists): update only what the changes touch.
- **Explore** (Recommended when `documentation/flow.md` does not exist): read the repository and document everything.

### 2a. Diff

- Default range: everything since the branch left `main`, including uncommitted and untracked files (`git diff $(git merge-base HEAD main)` plus `git status --porcelain`). Use a PR, commit or range instead if the user names one (`gh pr diff <n>`).
- If the range is empty, say so and offer **Explore**.
- Map changed files to use cases through the `Source` list of each use case in `flow.md`, then check callers of the changed symbols (`codegraph_explore` if `.codegraph/` exists) to catch new or indirectly affected use cases.
- The diff only says where to look. Read the current code of each affected flow before redrawing it.
- Add sections for new use cases, delete sections of removed ones, leave untouched sections alone.
- Update `overview.md` only if the stack, the rules or the list of use cases changed.

### 2b. Explore

- Find the entry points: HTTP endpoints, background workers, message consumers, UI actions that call a service, CLI commands. Each one that does something for a user or another system is a use case.
- Follow each from the entry point to its last effect (`codegraph_explore` if `.codegraph/` exists, otherwise Grep and Read).
- A project with no behavior yet (empty skeleton) gets no diagram.
- Leave out test tooling: tests, and tools that exist only to exercise the system (e.g. the test alert page in `AlertIntake.Ui`). They get no use case, diagram or stack row, in both modes.

### 3. Write `documentation/flow.md`

One `##` section per use case:

````markdown
# Flows

## <Use case name>

- **Trigger:** <who or what starts it>
- **Result:** <what has happened when it succeeds>

```mermaid
sequenceDiagram
    actor AM as Alertmanager
    participant EP as Alertmanager endpoint
    participant S as AlertIntakeService
    participant R as IIncidentRepository

    AM->>EP: POST /alerts/alertmanager
    EP->>S: intake(batch)
    alt batch invalid
        S-->>EP: ErrorDto
        EP-->>AM: 400 + error code
    else valid
        S->>R: store incidents
        S-->>EP: intake result
        EP-->>AM: 202
    end
```

### Rules

- <business rule or limit enforced by the code, e.g. "resolved alerts are ignored">

### Source

- `<path of each file the flow runs through>`
````

- The snippet shows the format only. Take participants, calls and branches from the code.
- Participants are real types or external systems. Skip mappers, DTOs and DI wiring unless they make a decision.
- Draw every branch that changes the outcome (`alt`, `opt`, `loop`), including error responses.
- Keep it readable: if a diagram needs more than about 25 messages, split the use case.
- Avoid `;` in message labels, Mermaid treats it as a line break.

### 4. Write `documentation/overview.md`

```markdown
# <Project> — as is

- <one line: what the system does today>
- Verified at: `<short commit sha>`<, plus uncommitted changes>

## Use cases

| Use case | Trigger | Diagram |
|---|---|---|
| <name> | <trigger> | [flow](flow.md#<section-anchor>) |

## Stack

| What | Used for |
|---|---|

## Rules

- <rule in a few words> — [<file>](../.claude/conventions/<file>.md)

## Not implemented yet

- <item from README design that the code does not have>
```

- **Stack:** take it from `*.csproj`, `Directory.Packages.props` and `Directory.Build.props`, not from memory. Leave out test frameworks and test libraries (test runners, assertions, mocks, test hosts). Add versions only where they matter (target framework, major library versions).
- **Rules:** from `.claude/conventions/` and the guardrails in `README.md` and `CLAUDE.md`. Summarize and link, never copy, so there is one place to change a rule.
- A guardrail the code does not enforce yet is marked `(not enforced yet)`.

### 5. Report

- List added, updated and removed use cases.
- List mismatches found between code and `README.md` or conventions. Report them, do not fix code or `README.md` without being asked.
- Do not commit. Git goes through `gitter` on request.
