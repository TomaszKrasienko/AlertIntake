---
name: code-explore
description: Step 2 of feature-plan (run only by feature-plan, never directly). Checks how ready the codebase is for a feature described in .claude/documents/<feature-name>/business-exploration.md. If the user asks how ready the code is, run feature-plan instead. Launches several code-explorator subagents in parallel, each on a different area of the code, and merges their reports into a readiness report returned in the conversation (no file is written).
user-invocable: false
---

# code-explore

Step 2 of `feature-plan` (see `.claude/conventions/process.md`), after `business-explore`: maps the business picture of a feature onto the current code and answers "how ready is the code, and what is missing?". The result is a report in the conversation, **not a file**: it feeds the `feature-plan` skill, which writes `PLAN.md`. Language follows `CLAUDE.md`; exception: the merged report is in English (it feeds `PLAN.md`).

## Prerequisites

- Input from `feature-plan`: `<feature-name>`.
- `.claude/documents/<feature-name>/business-exploration.md` must exist. If it does not, stop and return to `feature-plan` (it runs `business-explore` first).
- Do **not** write `code-exploration.md` or any other file.

## Process

### 1. Prepare

- Read `business-exploration.md`, `README.md`, `CLAUDE.md`, and the convention index.
- Get a quick map of the repo yourself (Glob for `*.slnx`, `*.csproj`, top-level dirs; `codegraph_explore` if `.codegraph/` exists). Keep it shallow: the subagents do the deep reading.
- **No code yet:** if there is no `*.csproj` in the repo, do not launch subagents. Skip to step 4 and write the report yourself: every area **Missing**, "What exists" lists only the solution file and docs, gaps derived from the business exploration and README components.

### 2. Choose focus areas

- Derive **2-5 focus areas** from the feature's expected outcome, business flow and constraints, matched to where that work would live in the code. Always more than one.
- Typical areas for this project (pick and adapt, do not use all blindly):
  - Entry point: HTTP endpoint, request model, authentication, validation.
  - Domain and storage: incident model, in-memory repository, deduplication, concurrency.
  - Processing: background worker, claiming, leases, retries.
  - Agent workflow: MAF workflow, tools, guardrails, model access.
  - Integrations: Git, build/test runner, PR creation, Prometheus/Alertmanager config.
  - Quality: solution structure, build settings, tests and test infrastructure.
- Areas must not overlap. For each, write 2-5 concrete questions derived from the feature (e.g. "Is there a place to register a singleton repository?", "Do any tests exercise the endpoint?").
- If the repo has little code (a few projects), still use at least 2 areas (e.g. "solution structure and build" + the main area the feature touches) and expect **Missing** ratings.

### 3. Launch subagents

- Launch one `code-explorator` subagent per area with the Agent tool (`subagent_type: code-explorator`), **all in the same message** so they run in parallel.
- Each prompt contains: feature name, path to `business-exploration.md`, the focus area, its questions, and a reminder to stay read-only and in scope.
- Wait for all reports. If one fails or is clearly off-scope, relaunch it once with a sharper prompt; otherwise note the gap.

### 4. Merge into a report

- Do not paste the reports raw: deduplicate, resolve contradictions (check the code yourself if two reports disagree), keep `path:line` citations.
- Output the merged report in the conversation, in this shape:

  ```markdown
  ## Code exploration: <feature-name>

  - **Overall readiness:** Ready | Partial | Missing — <one line>

  | Area | Readiness | Key reason |
  |------|-----------|------------|
  | <area> | Partial | <...> |

  ### Findings by area
  #### <Area>
  - **Exists:** <element> — `path:line`
  - **Gaps:** <...>
  - **Reusable:** <...> — `path:line`

  ### Gaps to close (ordered by dependency)
  1. <...>

  ### Risks and conflicts
  - <...>

  ### Open questions
  - <What the code cannot answer; mark those that need a business decision>
  ```

- Overall readiness is the weakest rating among areas that the feature cannot do without.

### 5. Wrap up

- Hand the report over to `feature-plan` and let it continue. Do not implement.
