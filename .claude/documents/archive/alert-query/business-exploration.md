# alert-query: business exploration

## Context
- Fetch the alerts that AlertIntake has saved (stored as incidents).
- An unplanned draft of `GET /alerts` was written and then removed on the user's decision; implementation starts from tests.

## Goal
- Make it possible to see what AlertIntake accepted and stored; today it can only be sent alerts.
- Verify intake and deduplication without a debugger.

## Actors
- **Developer:** reads saved alerts through the API or the UI.
- **AlertIntake service:** returns the stored incidents; read-only.
- **Alertmanager / Testing workflow tab:** source of the alerts; unchanged by this feature.

## Expected outcome
- The API returns all saved alerts, newest first, and a single saved alert by its id.
- A new UI tab shows the list; selecting a row shows the full details of that alert.

## Success criteria
- The list contains every saved alert, newest (by save time) first.
- With nothing saved, the list is a successful, empty result.
- A saved alert can be fetched by id, with all its stored data.
- An unknown id gives a "not found" answer with an error code.
- Duplicate and resolved alerts do not show up as extra entries.
- The UI tab loads the list when opened and reloads it with a Refresh button.
- Selecting a row shows full labels and annotations, fetched by id.
- The UI tells apart: list loaded, empty list, API unavailable.
- Alert content is shown as plain text, never interpreted as markup.
- Reading changes nothing in the store.

## Scope
- **In:**
  - Fetching all saved alerts and one by id.
  - API access to both.
  - New UI tab: list and details, loaded on open and on Refresh.
- **Out:**
  - Filtering, sorting options, paging.
  - Automatic refresh.
  - Redaction of alert content.
  - Authentication.
  - Editing or deleting alerts, status changes.
  - Log evidence and "needs human" data (belongs to `log-evidence`).
  - Durable storage.

## Business flow

```mermaid
flowchart LR
    AM[Alert source] -->|alert| S[(Saved alerts)]
    D[Developer] -->|opens tab / Refresh| L[List, newest first]
    S --> L
    L -->|selects row| X{Id exists?}
    S --> X
    X -->|yes| DT[Full details]
    X -->|no| NF[Not found]
```

## Constraints and risks
- Alert content is untrusted: rendered as text only; links from it (generator URL) must not be trusted blindly.
- No authentication and no redaction: full content is readable by anyone who can reach the API; trusted network only.
- In-memory storage: the list is empty after an API restart.
- No paging: the response grows with the number of saved alerts.
- `log-evidence` (planned, not implemented) changes the same stored alert; whichever lands second adapts.

## Decisions
- Who uses it in the first version? → API and a UI view.
- What can be fetched? → list (newest first) and single alert by id (not found when missing).
- What content is returned? → everything as stored, no redaction.
- Existing draft of `GET /alerts`? → removed; implement test-first from the plan.
- UI shape? → new tab with a list and a details view.
- UI refresh? → on opening and with a Refresh button.

## Open questions
- None identified.
