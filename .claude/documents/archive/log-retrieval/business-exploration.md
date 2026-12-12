# Log retrieval: business exploration

## Context
- First part of the split `log-evidence` feature: only getting logs of a service from a point in time.
- Knows nothing about incidents, alerts or the analysis workflow. `log-evidence` will use it as the first workflow step.
- Decisions about the provider, limits and redaction are carried over from `log-evidence`.
- Update: the use case gets an API endpoint as its first caller, at the user's request.

## Goal
- Provide one safe way to get a service's logs around a given moment: bounded in size and free of known secrets and personal data.
- Deliver and review this part on its own, before incidents and the workflow are involved.

## Actors
- **API client (developer):** asks for logs of a service around a moment through an endpoint.
- **Workflow's evidence step (later, `log-evidence`):** uses the same use case directly, not through the endpoint.
- **Log provider (Seq now, others later):** read-only source of logs.

## Expected outcome
- The caller gives a service, an optional environment and a moment, and gets back redacted, size-limited logs, newest first.
- The caller can tell apart: logs found, no logs, invalid request, provider unavailable.

## Success criteria
- An API client can request logs and gets either the logs, a "bad request" answer with a code, or a "provider unavailable" answer with a code.
- Only logs of the requested service (and environment, if given) from the time window are returned.
- A missing service, or a service or environment with forbidden characters, is rejected and the provider is not queried.
- The result never exceeds the line and size limits; the caller is told when something was cut.
- Secrets and personal data matching the known patterns are redacted.
- No logs → a successful, empty result.
- Provider error or timeout → an error with a code; no retry.
- A second provider can be added without changing the use case.

## Scope
- **In:**
  - API endpoint that calls the use case.
  - Log retrieval use case: validate the request, query, redact, limit.
  - Log provider abstraction and its Seq implementation.
- **Out (stays in `log-evidence`):**
  - Reading service and start time from an incident's labels.
  - Saving logs on an incident and the "needs human" status.
  - Queue, background worker and the analysis workflow.
- **Out (other features):** endpoint authentication, UI for logs, other providers, local test environment, README update.

## Business flow

```mermaid
flowchart LR
    C[API client] --> R[Request: service, environment, moment] --> V{Valid?}
    V -- no --> E1[Error: invalid request]
    V -- yes --> Q[Query provider: time window, Warning+]
    Q --> P{Provider result}
    P -- error or timeout --> E2[Error: provider unavailable]
    P -- no logs --> N[Empty result]
    P -- logs --> X[Redact] --> L[Limit size] --> O[Logs, newest first]
```

## Constraints and risks
- The API has no authentication yet, and logs are more sensitive than alert intake: anyone who can reach the endpoint can read (redacted) logs of any service.
- Logs are untrusted input: redacted and bounded before they leave the use case.
- Redaction is best-effort: unknown patterns can slip through.

## Decisions
- How is `log-evidence` delivered? → Split; log retrieval comes first as a separate use case.
- Provider? → Seq behind an abstraction; the Seq implementation lives in a new Infrastructure project.
- Defaults (configurable)? → From 15 min before to 5 min after the moment; at most 200 lines and 32 KB; levels Warning and above.
- Redaction scope? → Bearer/JWT tokens, secret-like key=value pairs, connection-string passwords, e-mails, IPv4 addresses, card numbers; replaced with a typed marker.
- Retries? → None.
- Who calls the use case first? → An API endpoint.
- Where is the endpoint available? → In every environment, like the alert endpoint; the API must be reachable only from a trusted network until authentication exists.

## Open questions
- Which Seq property carries the service name in logs of real applications (`service` or `service.name`)?
