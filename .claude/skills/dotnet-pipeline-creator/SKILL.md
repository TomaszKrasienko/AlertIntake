---
name: dotnet-pipeline-creator
description: Use when the user wants to create, extend or document a CI/CD pipeline for a .NET project - says "create pipeline", "stwórz pipeline", "napisz .gitlab-ci.yml", "dodaj workflow GitHub Actions", "dodaj pipeline CI/CD dla .NET", "udokumentuj pipeline", asks for build/test/mutation/coverage/image/deploy stages, or wants to refactor, audit or "popraw/zrefaktoruj" an existing pipeline. For GitHub Actions and GitLab CI/CD. Explores knowledge sources, interviews the user in themed rounds, writes human documentation with Mermaid diagrams, then generates the pipeline files. Not for Azure DevOps.
---

# dotnet-pipeline-creator

Builds a CI/CD pipeline for a .NET repo from three inputs: knowledge sources, a short themed interview, and the rules in `specification/`. Works for **GitLab CI/CD** and **GitHub Actions**. Nothing is written before the user approves the summary (step 3).

## Language rules

- This file, `specification/`, the generated documentation and YAML comments are in **English**.
- Questions and summaries shown to the user are in **the language of the user's prompt**.
- Ask through `AskUserQuestion`, max 4 questions per call. One call = one series.

## Platform files

Step 1 picks the platform. Specification files are split by filename prefix:

| Prefix | Used for |
| --- | --- |
| `gitlab_` | GitLab CI/CD only. Read these only when the platform is GitLab. |
| `github_` | GitHub Actions only. Read these only when the platform is GitHub. |
| none (`project_rules.md`) | Shared by both platforms. Always read. |

Below, `<platform>` means `gitlab` or `github`. Each platform has the same six files:

| File | Role |
| --- | --- |
| `<platform>_rules.md` | Good practices, dictionary, index of **[KS]** items. |
| `<platform>_interview.md` | Question catalogue and defaults. |
| `<platform>_pipeline-patterns.md` | YAML skeletons and file layout. |
| `<platform>_doc-template.md` | Human documentation template. |
| `<platform>_existing-pipeline.md` | Audit and refactor mode. |
| `<platform>_project_spec_template.md` | Block appended to `project_rules.md`. |

## Knowledge sources

Read in this order; later ones override earlier ones:

1. `specification/<platform>_rules.md` - general good practices, with a dictionary and an index of **[KS]** items (values that must come from a knowledge source or the interview). Always applies. "Knowledge source" means this `specification/` folder or the existing pipeline files with their includes.
2. [specification/project_rules.md](specification/project_rules.md) - project-specific decisions already agreed (thresholds, TTLs, tier, NuGet source, runners). Shared by both platforms.
3. The target repo: existing pipeline files (`.gitlab-ci.yml`, `.gitlab/pipelines/*` or `.github/workflows/*`), `global.json`, `*.sln`/`*.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `packages.lock.json`, `dotnet-tools.json`, `stryker-config.json`, `Dockerfile`, test projects, and the documentation file if it exists.

## Modes

Step 1 decides the mode:

- **New pipeline** - no pipeline files for the chosen platform. Follow steps 2-7 below.
- **Existing pipeline** - at least one exists. Follow `specification/<platform>_existing-pipeline.md` (audit, keep-or-change interview, record kept solutions, refactor plan, refactor). It reuses steps 1, 4 and 7 of this file. Entries it records in `project_rules.md` override the rules file.

If unsure, ask which mode the user wants.

## Process

### 1. Explore (silent, no questions yet)

Use `codegraph_explore` when the repo has `.codegraph/`, otherwise Glob/Grep. Collect: SDK version, solution layout, unit vs integration test projects (integration = Testcontainers, DB, HTTP hosts), whether Stryker is already configured, Dockerfile and whether it compiles inside the image, lock files, monorepo or not, existing pipeline files, default branch.

Pick the platform: `.gitlab-ci.yml` or a `gitlab` remote means GitLab; `.github/` or a `github.com` remote means GitHub. If both or neither are present, ask. Then pick the mode (see Modes). Build a list of facts with their source file.

### 2. Interview (4 themed series, 3-5 questions each)

Question catalogue and defaults: `specification/<platform>_interview.md`.

- Skip every question that a knowledge source already answers. Collect these as "accepted from sources".
- Every question has a recommended default as the first option.
- Run the series in order A -> B -> C -> D. If a series has fewer than 3 open questions, merge it into the next one.
- Never assume CD scope beyond what series D records.

### 3. Summary gate (GATE: stop and wait)

Show: (a) answers from the interview, (b) "accepted from sources" with file names, (c) the planned file list, (d) a short job list marking parallel jobs. Ask for one confirmation. Do not write files before it.

### 4. Write human documentation

Path = answer to question A1 (default in the interview file). Use `specification/<platform>_doc-template.md`. It must contain two Mermaid diagrams: artifact lifecycle and pipeline sequence with parallel places marked (`par` blocks). If the file exists, update it, never discard user text outside the generated sections.

### 5. Write the pipeline

Patterns: `specification/<platform>_pipeline-patterns.md`.

- Create only the files the agreed scope needs.
- Apply every rule from `<platform>_rules.md`. When a rule and a project decision conflict, the project decision wins and the conflict is noted in a YAML comment and in the docs.
- Validate with the command given in the patterns file (`glab ci lint` / `actionlint`, otherwise a YAML parse) and re-read the files for `needs` typos.

### 6. Persist decisions

Append the confirmed answers to `specification/project_rules.md` under a dated heading, so the next run skips them. Template: `specification/<platform>_project_spec_template.md`. Show the diff to the user.

### 7. Report

List files created, parallel jobs, open items (anything left on a default), and what the user must configure on the platform (the list is in the platform's rules file, section "Manual settings").

## Degrees of freedom

- Steps 3, 5 (rules application) and 6, and in existing-pipeline mode the plan gate (E4), recording kept solutions (E3) and the refactor (E5): **low** - follow exactly, no improvisation, no edits before the gate, never remove a solution the user did not answer about.
- Step 2 question wording and step 4 prose: **high** - adapt to the project.

## Output checklist

- [ ] Platform chosen and only its `<platform>_*` files used.
- [ ] Documentation file at the agreed path with both Mermaid diagrams.
- [ ] The pipeline entry file has no job definitions where the platform pattern says so (GitLab: structure and includes only).
- [ ] Unit tests use a matrix over test projects; integration tests are a separate job.
- [ ] Mutation tests (Stryker) are their own job, per the interview answers.
- [ ] No `allow_failure` / `continue-on-error` on gate jobs; the only exception is the informational format check from project rules.
- [ ] `project_rules.md` updated.
- [ ] Existing-pipeline mode only: every non-compliant solution has a keep/change answer, kept ones are in `project_rules.md` before the plan, and the plan was approved before any edit.
