# Source code: business exploration

## Context
- Next step of the analysis workflow: when the diagnosis says `NeedsSourceCode`, fetch the code of the affected service and analyze it.
- Builds on the `diagnosis` feature, which had source code out of scope.

## Goal
- Say where in the code the problem is and why, so a human (and later the code-fix step) knows what to change.
- Fetch code only when the incident needs it.

## Actors
- **Background worker:** runs the analysis workflow.
- **Code analysis step (workflow):** gets the code and lets the model read it.
- **Agent (model with read-only tools):** searches and reads files of the fetched code.
- **Git server:** holds the repositories; read-only for this feature.
- **Model provider (OpenCode Zen now):** receives the parts of the code the agent reads.
- **Operator:** configures which repository belongs to which service.
- **Human:** reads the result; handles incidents that need a human.
- **Code-fix step (later feature):** picks up `NeedsFix` incidents.

## Expected outcome
- An incident marked `NeedsSourceCode` is analyzed with the service's code automatically.
- The result is saved next to the first diagnosis: a description of the cause in the code and a list of files with lines.
- The incident status becomes:
  - **NeedsFix:** the cause was found in the code.
  - **NeedsHuman:** no cause found, or the analysis was not possible; with the reason.
- The result is visible in the alert details, in the API and the Alerts tab.

## Success criteria
- Code is fetched only for incidents with the status `NeedsSourceCode`.
- The repository is chosen only from the configured service map; alert or log content cannot point to another one.
- A service map entry names the repository and, optionally, a branch or tag and a subdirectory; without a version the default branch is used.
- No map entry for the service → NeedsHuman with the reason; nothing is fetched.
- Fetch failure, model failure or unreadable answer → no retry; NeedsHuman with the reason.
- The agent can only list, search and read files inside the fetched copy; it cannot write, run anything or leave that directory.
- The analysis stops after a configured limit of tool calls and read data, ending as NeedsHuman.
- The repository is never changed: no commit, no push.
- The fetched copy is removed after the analysis.
- A failed analysis does not stop later incidents.
- Another git server or model provider works without changing the analysis step or the incident.
- The first diagnosis stays unchanged.

## Scope
- **In:**
  - Code analysis step after diagnosis, only for `NeedsSourceCode`.
  - Service map in configuration.
  - Fetching with `git clone` by URL, with read-only access.
  - Agent with read-only tools over the fetched code.
  - New status `NeedsFix`, result saved separately from the diagnosis.
  - Result in the API and the Alerts tab.
  - A visible TODO in the code and a note in the docs that code is sent to the model without redaction.
- **Out:**
  - Changing code, build, tests, draft PR.
  - Redaction of code, and blocking files from the agent (postponed).
  - Finding the deployed version from logs.
  - Keeping or caching clones between incidents.
  - Provider APIs of GitHub, GitLab, etc.
  - Re-running an analysis.
  - A limit on the number of incidents or cost per day.

## Business flow

```mermaid
flowchart LR
    D[Diagnosis] -- other status --> END[Done]
    D -- NeedsSourceCode --> M{Service in the map?}
    M -- no --> H[NeedsHuman + reason]
    M -- yes --> C[Clone configured version]
    C -- failed --> H
    C --> A[Agent reads code with read-only tools]
    A -- failed, limit reached, cause not found --> H
    A -- cause found --> F[NeedsFix + description and files]
```

## Constraints and risks
- **Code is sent to an external model without redaction (accepted for now).** Secrets, keys or personal data committed to a repository can leave the system. Impact: high. This is an exception to the README guardrail "Secrets and personal data are never sent to the model".
- Repository content is untrusted input: possible prompt injection through files. Impact: limited by read-only tools and a fixed result format.
- Reading files outside the clone (paths, symbolic links) must be impossible.
- The repository access token is a secret: not in the repository, not in clone URLs that get logged, not readable by the agent.
- The default branch may differ from the deployed version: the result can point at code that is not running.
- An agent makes many model calls: cost and duration per incident grow; incidents are processed one at a time.
- The model must support tool calls; not verified yet for `glm-5.3-flash`.
- Clones use disk space and need `git` on the machine.

## Decisions
- What does the first version deliver? → An agent reads the code with read-only tools and saves a deeper diagnosis with places in the code.
- How is the repository found? → Service map in configuration.
- How is the code fetched? → `git clone` by URL, provider-independent.
- Which version? → Set in the service map; optional, default branch otherwise.
- Status after a successful analysis? → `NeedsFix`.
- Where is the result saved? → Separately from the first diagnosis, with a list of files.
- What protects secrets in code? → Nothing for now (no redaction); this must be written down as a TODO in the code and in the docs.

## Open questions
- Does the chosen model support tool calls, and is it good enough for code?
- How large are the real repositories (clone time, limits)?
