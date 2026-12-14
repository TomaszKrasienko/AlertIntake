# Log evidence: business exploration

## Context
- First step of the analysis workflow: collect application logs related to an incident, so the later diagnosis agent works on real logs, not only on alert labels.
- Replaces the earlier idea of a "logging-only worker" (README MVP step 1); the user wants real AI workflow usage, starting with evidence.
- Update after code exploration: placement, trigger, query defaults and redaction scope decided (see Decisions).
- Update: the local test environment (docker-compose, test logs from the UI) is removed from scope at the user's request; it comes later.
- Update: the analysis workflow now starts automatically after an incident is saved, with log evidence as its first step; the manual development-only trigger is dropped.
- Update: split at the user's request. Getting logs became the separate feature `log-retrieval`, built first.
- Update: `log-retrieval` is done (query, redaction, limits, provider abstraction, Seq). This document now covers only what is left; the user also wants the evidence visible in the API and the UI.

## Goal
- Give the future diagnosis agent factual context (logs of the affected service around the alert time) instead of labels only.
- Make the analysis workflow start on its own, as the base for the next steps (diagnosis, then fix).
- Let a developer see what was collected for an alert, or why nothing was.

## Actors
- **Alertmanager / Testing workflow tab:** sends the alert that creates the incident.
- **Background worker:** reacts to a newly saved incident and starts the analysis workflow for it.
- **Evidence step (workflow):** for one incident, gets related logs through `log-retrieval` and saves them on the incident.
- **Developer:** reads the evidence in the API or the UI.
- **Human:** handles incidents whose evidence collection failed.
- **Diagnosis agent (later feature):** consumes the evidence; not part of this feature.

## Expected outcome
- A newly saved incident starts the analysis workflow automatically, without any human action.
- The logs of the affected service around the alert start are saved on the incident.
- The single-alert view (API and Alerts tab) shows the evidence, or why there is none, and whether the incident needs a human.

## Success criteria
- Each newly created incident starts the workflow exactly once; duplicate and resolved alerts do not start it.
- The alert sender gets its acknowledgement after the incident is saved, without waiting for the workflow.
- A failed workflow run does not stop later incidents from being processed.
- The logs are requested with the service (and environment, if present) from the alert labels and the alert start time; no other alert content reaches the query.
- Logs found → saved on the incident, including the information that something was cut.
- No logs found → evidence is saved and marked "no logs found"; the incident continues.
- Incident without a usable service label (missing or rejected) → evidence is marked "not collectable" with the reason; the log provider is not queried.
- Log provider error (e.g. Seq unavailable) → no automatic retry; the incident is marked as needing a human, with the reason.
- The single alert in the API returns the evidence, its status, and the "needs human" reason.
- The Alerts tab details show the same, with logs as plain text; "not collected yet" is distinguishable.

## Scope
- **In:**
  - Automatic start of the workflow in the background when a new incident is saved.
  - Analysis workflow with one step: evidence.
  - Reading service, environment and start time from the incident and requesting logs through `log-retrieval`.
  - Saving evidence and the "needs human" state on the incident.
  - Showing them in the single-alert API answer and in the Alerts tab details.
- **Out:**
  - Log query, redaction, size limits, provider abstraction and Seq (done in `log-retrieval`).
  - Diagnosis agent and any model call.
  - Code access (`search_code`, `read_file`, repository clone).
  - Evidence in the alert list (details only).
  - Leases, multi-instance processing and recovery after a restart.
  - Manual trigger endpoint, automatic retries, automatic UI refresh.
  - Prometheus, Alertmanager, OTel Collector, local test environment.
  - README update (the user will do it).

## Business flow

```mermaid
flowchart LR
    A[Alert] --> S[Incident saved]
    S --> ACK[Sender acknowledged]
    S -- new incident --> W[Worker starts workflow]
    W --> L{Evidence step: usable service label?}
    L -- no --> NC[Evidence: not collectable + reason]
    L -- yes --> Q[Get logs: service + alert start]
    Q --> P{Result}
    P -- provider error --> H[Incident: needs human + reason]
    P -- no logs --> NL[Evidence: no logs found]
    P -- logs --> E[Evidence: logs]
    NC --> V[Visible in alert details: API and UI]
    NL --> V
    E --> V
    H --> V
```

## Constraints and risks
- Logs are untrusted input: rendered as text only; redaction and limits come from `log-retrieval` and are best-effort.
- The API has no authentication: redacted logs on the alert details are readable by anyone who can reach the API; trusted network only.
- Correlation depends on alerts carrying a service label that matches the log service name; without it no logs can be found.
- The workflow starts right after the incident is saved, so the end of the time window may still be in the future: only logs available at that moment are collected.
- In-memory store and queue: evidence and pending workflow starts are lost on restart.
- README still describes "up to 3 attempts" for the worker; the user rejected that rule and will update README later.

## Decisions
- How are logs delivered to the model? → Deterministic evidence step, not an agent tool.
- Log backend? → Seq, behind a provider abstraction so other providers can be added easily.
- How is the log query built? → Server-side from whitelisted alert labels and a time window around the alert start, never from raw alert content.
- Where does the evidence end up? → Saved on the incident.
- No logs for the incident? → Continue and mark the evidence "no logs found".
- Failure handling (e.g. Seq unavailable)? → No retries; the incident is marked as needing a human. The "3 attempts" rule is rejected.
- ~~Is the worker part of this feature? → No; evidence step, provider abstraction and Seq only. Worker is a separate feature.~~ superseded, see "What starts the workflow".
- ~~Test environment? → docker-compose with Seq, API and UI; the UI Testing workflow tab can also write matching test logs to Seq.~~ superseded, see below.
- ~~Show evidence in the UI? → Not now.~~ superseded, see "Where is the evidence visible".
- README? → Not updated in this feature; the user will do it later.
- Where do the log abstraction and Seq live? → Abstraction and evidence logic in Application; Seq in a new Infrastructure project; MAF executor in the workflow project.
- ~~How is the evidence step triggered without a worker? → A development-only API endpoint that runs the workflow for one incident.~~ superseded, see "What starts the workflow".
- Query defaults (configurable)? → Window startsAt-15m..startsAt+5m; at most 200 lines and 32 KB; levels Warning and above; whitelisted labels: service (required), environment (optional).
- Local test environment in this feature? → No; docker-compose and test logs from the UI are out of scope for now.
- Redaction scope? → Delivered by `log-retrieval`.
- What starts the workflow? → Saving a new incident: alert → save → workflow → evidence as step 1. By an event, not a periodic check.
- Where is the evidence visible? → In the single-alert API answer and in the Alerts tab details.
- Another alert with the fingerprint of an incident that needs a human? → A duplicate: the incident is still open, so no new incident and no new workflow run.

## Open questions
- Which Seq property carries the service name in logs of real applications (`service` or `service.name`).
