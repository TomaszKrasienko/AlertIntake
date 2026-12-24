# Existing pipeline mode (audit, keep-or-change interview, refactor)

Used when the repo already has `.github/workflows/*`. Goal: refactor towards `github_rules.md` without silently discarding solutions the team chose on purpose.

## Contents
- E1 Audit
- E2 Keep-or-change interview
- E3 Record kept solutions
- E4 Refactor plan (gate)
- E5 Refactor
- Templates

## E1 Audit (silent)

Read every pipeline file, following `include:` (reusable workflows `uses: ./.github/workflows/x.yml`, composite actions in `.github/actions/`). For each notable solution record: id (S1, S2...), theme (A-D, as in `github_interview.md`), `file:line`, what it does, and a verdict against `github_rules.md`:

- **compliant** - matches a rule.
- **deviates** - conflicts with a rule (name the rule section, e.g. 8 Artifacts).
- **specific** - a project value or choice no rule covers (image names, thresholds, TTLs, custom scripts, tooling).
- **unknown** - purpose unclear; ask what it is for.

Look at least at: stages and `needs`, `concurrency` and `permissions`, `on:` triggers and `paths`/`branches` filters, `if:` conditions, duplicated jobs and steps, cache and artifacts (keys, `retention-days`, `if: always()`), restore/build/test flags (`--no-build`, `--locked-mode`, `-c`), test layout and coverage, reports (junit, cobertura, codequality), format and scans, `continue-on-error`, `timeout-minutes`, `concurrency`, `permissions`, action pinning (SHA vs tag), image build/tag/push, secrets and variables, `GITHUB_TOKEN` scope, deploy jobs, `fetch-depth`, SDK image vs `global.json`.

Never change files in this phase.

## E2 Keep-or-change interview

Ask only about **deviates**, **specific** and **unknown** solutions. **compliant** ones are not asked; list them in the gate summary. Never delete a solution without an answer.

- Group by theme, 3-5 questions per series, max 4 per `AskUserQuestion` call. Merge series with fewer than 3 items.
- One question per solution, quoting `file:line` and what it does and, for deviations, which rule it breaks and why the rule exists.
- Options: **Keep** (becomes a project rule), **Change to the rule** (Recommended for deviations), **Keep for now** (conscious exception, to be revisited), plus "Other". For **unknown**: **Needed - keep** / **Remove**.
- For **specific** solutions the default option is **Keep**.
- If the user keeps a solution, ask nothing more about it. If it needs a value you cannot read (e.g. the reason), put the reason as "not given".
- After the solutions, ask the usual interview questions only for **[KS]** values still missing (see `github_interview.md`).

## E3 Record kept solutions

Before planning, append every **Keep** and **Keep for now** to `project_rules.md` under `## Kept from existing pipeline (<YYYY-MM-DD>)`, one bullet each, in the format below. Show the diff. From now on these entries override `github_rules.md` for this project.

```markdown
- <solution in one imperative sentence> (was: <file:line>; deviates from rules §<n> | specific). Reason: <user's reason | not given>. Status: keep | keep for now - revisit.
```

Do not record solutions the user chose to change, or compliant ones, except project values (thresholds, TTLs, names), which go in as plain facts.

## E4 Refactor plan (GATE: stop and wait)

Show the plan, then wait for approval; do not edit any file before it.

1. Table of changes, ordered by risk (lowest first, one logical change per row).
2. Mermaid `flowchart` or `sequenceDiagram` of the target pipeline with parallel places marked (`par`), plus a one-line list of what moved vs the current one.
3. Kept solutions (from E3) and compliant ones left untouched.
4. Behaviour changes the user will notice (e.g. job names, new gates, different artifact expiry).
5. Manual GitHub settings needed.

Ask one confirmation: **Apply the plan** (Recommended) / **Change the plan** / **Apply only part** (then ask which rows).

## E5 Refactor

- Edit existing files in place; keep file names and the names of jobs the user kept. Rename or move a job only when its plan row says so.
- Apply rows one by one in plan order; after each logical group re-validate (`actionlint`, else YAML parse).
- Do not weaken a gate to make the pipeline pass. If a refactor step breaks a job you cannot fix, revert that row and report it.
- Then update or create the human documentation at the agreed path (same template as a new pipeline, plus a "Changes from the previous pipeline" section), and `project_rules.md` with the final decisions.
- Report: rows applied, rows skipped and why, kept exceptions, manual GitHub settings.

## Templates

Audit table shown in the gate:

| ID | Theme | Location | Solution | Verdict | Rule |
| --- | --- | --- | --- | --- | --- |
| S1 | B | `.github/workflows/ci.yml:34` | Tests run in one job for all projects | deviates | 1 |

Plan table:

| # | Change | From | To | Rule | Risk |
| --- | --- | --- | --- | --- | --- |
| 1 | Add `concurrency` and `permissions` | none | cancel-in-progress, contents: read | 10, 11 | low |
