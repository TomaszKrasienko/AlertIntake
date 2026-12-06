# Alert intake: business exploration

## Context
- Feature for receiving alerts from Alertmanager (MVP step 1 from `README.md`).
- Alerts arrive by webhook, are deduplicated and stored as incidents for later analysis.
- Update: authentication removed from this feature's scope at the user's request; it comes later.

## Goal
- Reliably capture every firing alert from Alertmanager as an incident, without creating duplicates.
- Provides the input queue for the later worker and analysis workflow.

## Actors
- **Alertmanager:** sends webhook notifications (groups of alerts) to AlertIntake.
- **AlertIntake service:** validates, deduplicates and stores incidents.
- **Worker (later feature):** consumes stored incidents; not part of this feature.

## Expected outcome
- A firing alert sent by Alertmanager becomes exactly one open incident in the store.
- Repeated notifications for the same alert do not create new incidents.
- The sender gets an acknowledgement only after the incidents are persisted.

## Success criteria
- A webhook with firing alerts is acknowledged as accepted (`202`) after persisting.
- Each firing alert in a group creates its own incident.
- A firing alert whose fingerprint already has an open incident does not create a new incident.
- Resolved alerts are accepted but create or change nothing.
- A malformed payload is rejected and nothing is stored.

## Scope
- **In:** webhook endpoint, application service with intake logic (deduplication, filtering), in-memory incident repository.
- **Out:** authentication (Bearer), worker (claim, lease, retries), analysis workflow, handling of resolved alerts, durable storage, multi-instance support.

## Business flow

```mermaid
flowchart LR
    AM[Alertmanager] -- webhook, group of alerts --> V{Valid payload?}
    V -- no --> R[Reject]
    V -- yes --> L[For each alert]
    L --> S{Status firing?}
    S -- resolved --> I[Ignore]
    S -- firing --> D{Open incident with same fingerprint?}
    D -- yes --> I
    D -- no --> N[Create open incident]
    N --> ACK[Accepted]
    I --> ACK
```

## Constraints and risks
- In-memory store: incidents are lost on restart; single instance only (decided in `README.md`).
- Store must be thread-safe: concurrent webhooks with the same fingerprint must not create two incidents.
- Alert content is untrusted input: validate and bound it; never log or forward secrets.
- Repeated notifications (Alertmanager `repeat_interval`) are normal and must stay cheap.
- No authentication in this version: the endpoint must not be exposed outside a trusted network until auth is added.

## Decisions
- When is an alert a duplicate? → Same Alertmanager fingerprint while an open incident exists for it.
- What to do with resolved alerts? → Accept and ignore (no incident created or changed).
- How many incidents per webhook? → One incident per alert in the group (dedup per fingerprint).
- Scope of this feature? → Endpoint + application service with the intake logic + in-memory repository; worker is a separate feature.
- Authentication in this feature? → No, removed for now; added in a later feature.

## Open questions
- Which incident fields are kept (labels, annotations, startsAt, generatorURL) and are there size limits?
- What closes an incident (so a fingerprint can create a new one)? Defined by the worker/workflow feature.
