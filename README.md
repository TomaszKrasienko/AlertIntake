# AlertIntake

An ASP.NET Core service that receives alerts, analyzes them with a Microsoft Agent Framework workflow, and proposes code fixes as pull requests. Status: in progress — alert intake endpoint and in-memory repository are implemented; the worker and analysis workflow are next.

## Flow

```mermaid
flowchart LR
    App[Application] -- OTLP --> P[Prometheus]
    P --> AM[Alertmanager]
    AM -- webhook --> API[AlertIntake]
    API --> DB[(In-memory repository)]
    DB --> W[Worker + MAF workflow]
    W --> D[Diagnosis]
    D --> F[Fix on a new branch]
    F --> T{Build and tests}
    T -- fail, retry limit --> F
    T -- pass --> PR[Draft PR]
    T -- limit reached --> H[Human]
    PR --> H
```

## Components

- **Endpoint:** `POST /alerts/alertmanager` (Alertmanager webhook v4); returns `202` once persisted.
  - One incident per alert in the group; an alert is a duplicate (no new incident) while an open incident with the same fingerprint exists.
  - Resolved alerts are accepted (`202`) and ignored.
  - Malformed payloads return `400` (problem details with an error `code`, e.g. `alerts.invalid_batch`); the whole batch is rejected and nothing is stored. Body limit 1 MB, at most 500 alerts per batch.
  - No authentication yet (planned as a separate feature): the endpoint must only be reachable from a trusted network.
- **Query:** `GET /alerts` returns the saved incidents, newest first (by fingerprint when saved at the same moment); `GET /alerts/{id}` returns one, or `404` with `code = incidents.not_found`. Alert content is returned as stored (no redaction), there is no paging, filtering or authentication, so the same trusted-network rule applies.
- **Validation:** FluentValidation validators in the Application project; expected failures are returned as `OneOf<TResult, ErrorDto>`, not thrown.
- **Repository:** in-memory incident store registered as a singleton (thread-safe). Incidents are lost on restart and only a single instance is supported; durable storage (e.g. PostgreSQL) is a later decision.
- **Worker:** atomically claims incidents from the repository, with a lease and up to 3 attempts.
- **Workflow:** collects evidence, diagnoses the issue, edits code on a new branch, runs build and tests, and opens a draft PR.

## Project layout

- `src/Api/AlertIntake.Api` — ASP.NET Core Web API (alert endpoint).
- `src/Ui/AlertIntake.Ui` — Blazor Web App (Interactive Server). The **Testing workflow** tab (`/testing-workflow`) generates an Alertmanager webhook (v4) from a form (alert name, service, summary, status, fingerprint) and posts it to the API at `AlertIntakeApi:BaseUrl`; it shows the response (`202` or the error `code` with details) and the sent payload. No client-side validation, so invalid alerts can be sent on purpose. The **Alerts** tab (`/alerts`) lists the saved alerts and shows the details of a selected one; it loads on opening and on **Refresh**, and renders alert content as plain text.
- `src/Workflows/AlertIntake.AnalysisWorkflow` — Microsoft Agent Framework analysis workflow.
- `src/Core/AlertIntake.Application` — application logic used by the API. Separate Domain and Infrastructure projects may be split out later.
- `tests/AlertIntake.Application.UnitTests` — unit tests (xUnit, Shouldly, NSubstitute).
- `tests/AlertIntake.Ui.UnitTests` — UI unit tests (test alert mapping and sender).
- `tests/AlertIntake.Api.IntegrationTests` — API integration tests (`WebApplicationFactory`, xUnit, Shouldly).

## Guardrails

- Evidence tools are read-only; code changes happen only in an isolated clone.
- The agent never pushes to protected branches, merges, or deploys.
- Build and tests run in a container without production secrets.
- CI configuration and secrets are off limits; changes to existing tests are flagged in the PR.
- Logs and alert content are treated as untrusted input.
- Secrets and personal data are never sent to the model.
- AlertIntake's own failures are reported directly to a human.

## MVP

1. Endpoint and in-memory incident repository.
2. Worker that claims incidents and runs the MAF analysis workflow with a real AI diagnosis agent (no logging-only stage).
3. Prometheus and Alertmanager with a single 5xx rule.
4. Code fix, build and tests, draft PR.
