# Diagnosis: business exploration

## Context
- Second step of the analysis workflow, after log evidence: an AI agent reads the alert and the collected logs and states what is probably wrong.
- Completes the real AI diagnosis part of README MVP step 2.
- The model provider for now is opencode; the system as a whole must not depend on any provider.

## Goal
- Give a human a first diagnosis of an incident without reading the logs by hand.
- Separate incidents that need source code to go further from those that do not, to prepare the later code-fix feature.

## Actors
- **Background worker:** runs the analysis workflow for a new incident.
- **Diagnosis step (workflow):** sends the alert and log evidence to the model and records the result.
- **Model provider (opencode Zen now, others later):** external service that produces the diagnosis.
- **Human:** reads the diagnosis; handles incidents that need a human.
- **Code-fix step (later feature):** picks up incidents that need source code; not part of this feature.

## Expected outcome
- An incident with collected logs gets a diagnosis automatically, without any human action.
- The diagnosis has the simplest possible form: a short text with the probable cause and one outcome.
- The outcome becomes the incident status:
  - **Diagnosed:** the cause is known and no code change is needed.
  - **NeedsSourceCode:** the cause points to the application code, which is needed to go further.
  - **NeedsHuman:** the model cannot determine the cause, or no diagnosis was possible.
- The diagnosis is visible in the alert details, both in the API and in the Alerts tab.

## Success criteria
- Each incident with collected logs is diagnosed exactly once.
- A diagnosed incident has a probable-cause text and one of the three statuses.
- No logs found, or logs not collectable → the incident becomes NeedsHuman with the reason; the model is not called.
- Incident already marked NeedsHuman by the evidence step → the model is not called.
- Model provider error or an unreadable answer → no retry; the incident becomes NeedsHuman with the reason.
- Nothing is sent to the model before secrets and personal data are redacted, in the logs and in the alert content.
- Text inside alerts or logs cannot set anything other than the diagnosis text and one of the three statuses.
- A failed diagnosis does not stop later incidents from being processed.
- Replacing the model provider does not change the diagnosis step or the incident.
- The alert details (API and Alerts tab) show the status, the diagnosis text and the reason for NeedsHuman.

## Scope
- **In:**
  - Diagnosis step after the evidence step in the workflow.
  - Saving the diagnosis on the incident.
  - New statuses Diagnosed and NeedsSourceCode.
  - Redaction of alert content before it is sent to the model.
  - One model provider (opencode Zen), replaceable through configuration and a separate adapter.
  - Diagnosis in the alert details: API and Alerts tab.
- **Out:**
  - Reading source code, or any tool use by the model.
  - Code fix, build, tests, draft PR.
  - Acting on NeedsSourceCode beyond setting the status.
  - A second model provider (only made possible).
  - Automatic retries.
  - Re-running a diagnosis, manually or automatically.
  - Confidence scores, suggested actions, several hypotheses.
  - Prometheus, Alertmanager, local test environment.

## Business flow

```mermaid
flowchart LR
    N[New incident] --> E[Evidence step]
    E -- log source error --> H[NeedsHuman + reason]
    E -- no logs / not collectable --> H
    E -- logs --> R[Redact alert content]
    R --> M[Model: alert + logs]
    M -- error / unreadable answer --> H
    M -- cause unknown --> H
    M -- cause known, no code needed --> D[Diagnosed]
    M -- cause in application code --> S[NeedsSourceCode]
```

## Constraints and risks
- Alert and log content is untrusted: possible prompt injection. Impact: wrong diagnosis or status; limited, because the model has no tools and no access to anything.
- Data leaves the system to an external provider: redaction is best-effort, so a missed secret would be disclosed. Impact: high.
- Provider data handling (retention, training) may differ per model: the chosen model must be checked before real data is sent.
- A model diagnosis can be wrong and look convincing: it is a hint for a human, not a fact.
- Every diagnosis costs money and there is no rate limit: an alert storm means many calls.
- The provider key is a secret: it must not be stored in the repository.
- In-memory store: diagnoses are lost on restart.
- A repeated alert for a diagnosed incident: see Open questions.

## Decisions
- How is opencode used? → Its hosted model gateway (OpenCode Zen) over HTTP with an API key, not a local opencode agent server.
- Which status after a successful diagnosis? → Diagnosed, NeedsSourceCode or NeedsHuman.
- No logs for the incident? → NeedsHuman at once; the model is not called.
- Where is the diagnosis visible? → API alert details and the Alerts tab.
- Diagnosis format? → The simplest possible (user's request): probable-cause text plus outcome.
- What does the model get? → Alert and log evidence only; no source code.
- Provider dependency? → None outside the provider adapter and its configuration (user's request).
- Retries on model failure? → None, as for log evidence.

## Open questions
- Which Zen model is used by default (it must be configurable)?
- Is a Diagnosed or NeedsSourceCode incident still "open", so a repeated alert with the same fingerprint creates no new incident? Assumption: yes, as for NeedsHuman today.
