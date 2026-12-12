# Log evidence: business exploration

## Context
- First step of the analysis workflow: collect application logs related to an incident, so the later diagnosis agent works on real logs, not only on alert labels.
- Replaces the earlier idea of a "logging-only worker" (README MVP step 1); the user wants real AI workflow usage, starting with evidence.
- Log backend for now is Seq; other providers (Loki, Elasticsearch) must be easy to add later.
- Update after code exploration: placement, trigger, query defaults and redaction scope decided (see Decisions).
- Update: the local test environment (docker-compose, test logs from the UI) is removed from scope at the user's request; it comes later.
- Update: the analysis workflow now starts automatically after an incident is saved, with log evidence as its first step; the manual development-only trigger is dropped.
- Update: split at the user's request. Getting logs (query, redaction, limits, provider abstraction, Seq) is now the separate feature `log-retrieval`, built first; this feature uses it.

## Goal
- Give the diagnosis agent factual context (logs from the affected service around the alert time) instead of labels only.
- Keep evidence collection predictable, bounded and safe before anything reaches a model.

## Actors
- **Alertmanager:** sends the alert that creates the incident.
- **Background worker:** reacts to a newly saved incident and starts the analysis workflow for it.
- **Evidence step (workflow):** for one incident, fetches related logs and records them as evidence.
- **Log provider (Seq now, others later):** source of application logs; read-only.
- **Human:** handles incidents whose evidence collection failed.
- **Diagnosis agent (later feature):** consumes the evidence; not part of this feature.

## Expected outcome
- A saved incident starts the analysis workflow automatically, without any human action.
- For an incident, the evidence step returns the logs of the affected service from a time window around the alert start, bounded in size, with secrets and personal data redacted.
- The evidence is saved on the incident.
- Switching the log provider does not change the evidence step or the incident.

## Success criteria
- Each newly created incident starts the workflow exactly once; duplicate and resolved alerts do not start it.
- The alert sender gets its acknowledgement after the incident is saved, without waiting for the workflow.
- A failed workflow run does not stop later incidents from being processed.
- Given an incident with a known service and start time, the evidence step returns the matching logs from that service and time window only.
- The log query is built only from whitelisted alert labels and the alert start time; free alert content never becomes part of the query.
- Returned logs never exceed the configured line and size limits.
- Secrets and personal data in logs are redacted in the stored evidence.
- No logs found → evidence is stored and marked "no logs found"; the incident continues.
- Incident without the required label (e.g. no service) → evidence is marked as not collectable with the reason; nothing is queried.
- Log provider error (e.g. Seq unavailable) → no automatic retry; the incident is marked as needing a human, with the reason.
- A second log provider can be added without changing the evidence step.

## Scope
- **In:**
  - Automatic start of the workflow in the background when a new incident is saved.
  - Evidence step that collects logs for an incident and saves them on the incident.
  - Failure handling: "no logs found" vs. "needs human" on provider error.
  - Reading the service, environment and start time from the incident and requesting logs through `log-retrieval`.
- **Out:**
  - Log query, redaction, size limits, provider abstraction and Seq (`log-retrieval`).
  - Leases, multi-instance processing and recovery after a restart.
  - Manual trigger endpoint.
  - Diagnosis agent and any model call.
  - Showing incidents or evidence in the UI.
  - Automatic retries of any kind.
  - Prometheus, Alertmanager, OTel Collector.
  - Other log providers (only made possible, not built).
  - README update (the user will do it).
  - Local test environment: docker-compose and writing test logs from the UI (later feature).

## Business flow

```mermaid
flowchart LR
    A[Alert] --> S[Incident saved]
    S --> ACK[Sender acknowledged]
    S -- incident created event --> W[Worker starts workflow]
    W --> L{Step 1, evidence: required labels present?}
    L -- no --> NC[Evidence: not collectable + reason]
    L -- yes --> Q[Query logs: service + time window]
    Q --> P{Provider result}
    P -- error --> H[Incident: needs human + reason]
    P -- no logs --> NL[Evidence: no logs found]
    P -- logs --> B[Limit size + redact secrets/PII]
    B --> E[Evidence saved on incident]
    NC --> E
    NL --> E
```

## Constraints and risks
- Logs are untrusted input (possible prompt injection, secrets, personal data): they must be bounded and redacted before being stored as evidence for the model.
- Redaction is best-effort; missed patterns could leak secrets to the model later. Impact: high; redaction must be tested.
- Correlation depends on alerts carrying a service label that matches the log service name; without it no logs can be found.
- Evidence step is read-only towards the log provider.
- In-memory incident store: evidence is lost on restart (as decided in `README.md`).
- The workflow starts right after the incident is saved, so the end of the time window may still be in the future: only logs available at that moment are collected.
- Pending workflow starts are kept in memory and lost on restart, together with the incidents.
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
- Show evidence in the UI? → Not now.
- README? → Not updated in this feature; the user will do it later.
- Where do the log abstraction and Seq live? → Abstraction and evidence logic in Application; Seq in a new Infrastructure project; MAF executor in the workflow project.
- ~~How is the evidence step triggered without a worker? → A development-only API endpoint that runs the workflow for one incident.~~ superseded, see "What starts the workflow".
- Query defaults (configurable)? → Window startsAt-15m..startsAt+5m; at most 200 lines and 32 KB; levels Warning and above; whitelisted labels: service (required), environment (optional).
- Local test environment in this feature? → No; docker-compose and test logs from the UI are out of scope for now (supersedes the earlier test-environment decision).
- Redaction scope? → Pattern list: Bearer/JWT tokens, secret-like key=value pairs (password, secret, api key, token), connection-string passwords, e-mails, IPv4 addresses, card numbers; replaced with a typed redaction marker.
- What starts the workflow? → Saving a new incident: alert → save → workflow → evidence as step 1. By an event, not a periodic check (no delay, no repeated scanning); approved by the user.

## Open questions
- Which Seq property carries the service name for logs sent by real applications (e.g. `service.name` from OTLP resource attributes vs. a plain `service` property).
