# AlertIntake

An ASP.NET Core service that receives alerts, analyzes them with a Microsoft Agent Framework workflow, and proposes code fixes as pull requests. Status: in progress — alert intake, log evidence, AI diagnosis and code analysis are implemented; code fix, build and tests and the draft PR are next.

## Flow

```mermaid
flowchart LR
    App[Application] -- OTLP --> P[Prometheus]
    P --> AM[Alertmanager]
    AM -- webhook --> API[AlertIntake]
    API --> DB[(In-memory repository)]
    DB --> W[Worker + MAF workflow]
    W --> D[Diagnosis]
    D -- needs source code --> C[Code analysis]
    C --> F[Fix on a new branch]
    F --> T{Build and tests}
    T -- fail, retry limit --> F
    T -- pass --> PR[Draft PR]
    T -- limit reached --> H[Human]
    PR --> H
```

## Components

- **Endpoint:** `POST /alerts/alertmanager` (Alertmanager webhook v4); returns `202` once persisted.
  - One incident per alert in the group; an alert is a duplicate (no new incident) while an incident with the same fingerprint is stored, whatever its status.
  - Resolved alerts are accepted (`202`) and ignored.
  - Malformed payloads return `400` (problem details with an error `code`, e.g. `alerts.invalid_batch`); the whole batch is rejected and nothing is stored. Body limit 1 MB, at most 500 alerts per batch.
  - No authentication yet (planned as a separate feature): the endpoint must only be reachable from a trusted network.
- **Query:** `GET /alerts` returns the saved incidents, newest first (by fingerprint when saved at the same moment); `GET /alerts/{id}` returns one, or `404` with `code = incidents.not_found`. Alert content is returned as stored (no redaction), there is no paging, filtering or authentication, so the same trusted-network rule applies.
- **Validation:** FluentValidation validators in the Application project; expected failures are returned as `OneOf<TResult, ErrorDto>`, not thrown.
- **Repository:** in-memory incident store registered as a singleton (thread-safe). Incidents are lost on restart and only a single instance is supported; durable storage (e.g. PostgreSQL) is a later decision.
- **Worker:** takes new incidents from an in-memory queue and analyzes them one at a time, without retries.
- **Workflow:** collects evidence, diagnoses the issue and, when the cause is in the application code, analyzes that code. Editing code on a new branch, running build and tests and opening a draft PR are planned.
- **Evidence:** logs of the affected service (label `service`, optional `environment`) around the alert start, read from Seq, redacted and size-limited.
- **Diagnosis:** a model reads the redacted alert and logs and states a probable cause. It has no tools and no source code.
  - Statuses: `Diagnosed` (cause known, no code change needed), `NeedsSourceCode` (cause in the application code), `NeedsHuman` (cause unknown, no logs, or a failure; the reason is saved).
  - The cause and status are shown in `GET /alerts/{id}` and in the Alerts tab. A diagnosis is a hint for a human, not a fact.
- **Code analysis:** only for `NeedsSourceCode`. The repository of the `service` label is cloned (`git clone`, shallow, no symbolic links), an agent reads it and the copy is removed.
  - The agent has three read-only tools (list, search, read), confined to the copy; it cannot write or run anything. Tool calls, data read and time are limited; nothing is retried.
  - Statuses: `NeedsFix` (cause found: description and files with lines, saved next to the first diagnosis) or `NeedsHuman` (with the reason: no repository configured, fetch or model failure, limit reached, cause not found).

## Configuration

- `Model` — provider of the diagnosis: `BaseUrl`, `Name`, `Timeout`, `ApiKey`. Default: OpenCode Zen with `deepseek-v4.1-flash`; any OpenAI-compatible `chat/completions` API works by configuration alone.
  - Keep the key out of the repository: `dotnet user-secrets set "Model:ApiKey" "<key>" --project src/Api/AlertIntake.Api` (Development) or the `Model__ApiKey` environment variable.
  - **Redacted alert content and logs are sent to this external provider.** Redaction is best-effort, so check the model's data policy before using real data.
- `Diagnosis:InstructionsPath` — file with the model instructions; a relative path starts at the application directory.
- `SourceCode` — `WorkingDirectory` (temporary copies; a relative path starts at the application directory), `CloneTimeout`, and `Repositories`: one entry per service with `Url` (`https` or `file`), optional `Ref` (branch or tag; otherwise the default branch) and `Subdirectory`. Needs `git` 2.31 or newer.
  - A read-only token per repository, kept out of the repository: `dotnet user-secrets set "SourceCode:Repositories:<service>:AccessToken" "<token>" --project src/Api/AlertIntake.Api`.
- `CodeAnalysis` — `InstructionsPath`, `MaxToolCalls` (30), `MaxReadBytes` (256 KB), `Timeout` (5 minutes). The `Model` settings are used; the model must support tool calls.
  - **Repository content read by the agent is sent to the model provider without redaction.** Secrets or personal data committed to a mapped repository can leave the system.
- `Seq` — log source; `Logs` — time window, minimum level and size limits.
- A missing or invalid setting stops the start.

## Project layout

- `src/Api/AlertIntake.Api` — ASP.NET Core Web API (alert and log endpoints).
- `src/Ui/AlertIntake.Ui` — Blazor Web App (Interactive Server). The **Testing workflow** tab (`/testing-workflow`) generates an Alertmanager webhook (v4) from a form (alert name, service, summary, status, fingerprint) and posts it to the API at `AlertIntakeApi:BaseUrl`; it shows the response (`202` or the error `code` with details) and the sent payload. No client-side validation, so invalid alerts can be sent on purpose. The **Alerts** tab (`/alerts`) lists the saved alerts and shows the details of a selected one; it loads on opening and on **Refresh**, and renders alert content as plain text.
- `src/Workflows/AlertIntake.AnalysisWorkflow` — Microsoft Agent Framework analysis workflow and all AI code (model port, prompts, provider adapters).
- `src/Core/AlertIntake.Application` — application logic: alert intake, incidents, log retrieval and redaction, the source code port. A separate Domain project may be split out later.
- `src/Infrastructure/AlertIntake.Infrastructure` — Seq log source and `git` source code fetcher.
- `tests/AlertIntake.Application.UnitTests` — unit tests (xUnit, Shouldly, NSubstitute).
- `tests/AlertIntake.AnalysisWorkflow.UnitTests` — workflow, diagnosis and model adapter unit tests.
- `tests/AlertIntake.Infrastructure.UnitTests` — log source unit tests.
- `tests/AlertIntake.Ui.UnitTests` — UI unit tests (test alert mapping and sender).
- `tests/AlertIntake.Api.IntegrationTests` — API integration tests (`WebApplicationFactory`, xUnit, Shouldly).

## Guardrails

- Evidence tools are read-only; code changes happen only in an isolated clone.
- The agent never pushes to protected branches, merges, or deploys.
- Build and tests run in a container without production secrets.
- CI configuration and secrets are off limits; changes to existing tests are flagged in the PR.
- Logs and alert content are treated as untrusted input.
- Secrets and personal data are never sent to the model. **Accepted exception:** repository content read during code analysis is not redacted.
- AlertIntake's own failures are reported directly to a human.

## MVP

1. Endpoint and in-memory incident repository.
2. Worker that runs the MAF analysis workflow with a real AI diagnosis agent (no logging-only stage).
3. Prometheus and Alertmanager with a single 5xx rule.
4. Code fix, build and tests, draft PR.
