# AlertIntake — as is

- Receives Alertmanager alerts, stores them as incidents in memory, collects their logs, has a model diagnose them and, when needed, find the cause in the source code
- Verified at: `79abb9e`

## Use cases

| Use case | Trigger | Diagram |
|---|---|---|
| Receive Alertmanager alerts | `POST /alerts/alertmanager` | [flow](flow.md#receive-alertmanager-alerts) |
| Collect log evidence for a new incident | queued incident | [flow](flow.md#collect-log-evidence-for-a-new-incident) |
| Diagnose an incident | evidence step finished | [flow](flow.md#diagnose-an-incident) |
| Analyze the source code of an incident | diagnosis step finished | [flow](flow.md#analyze-the-source-code-of-an-incident) |
| View saved alerts | `GET /alerts`, Alerts tab | [flow](flow.md#view-saved-alerts) |
| Retrieve logs | `GET /logs` | [flow](flow.md#retrieve-logs) |

## Stack

| What | Used for |
|---|---|
| .NET 10 (`net10.0`) | all projects |
| ASP.NET Core Minimal API | alert and log endpoints |
| Blazor Web App (Interactive Server) | Alerts tab |
| Microsoft Agent Framework Workflows 1.29 | analysis workflow |
| Microsoft Agent Framework Agents 1.29, Microsoft.Extensions.AI 11 (OpenAI) | code analysis agent and its tools |
| `git` 2.31+ | cloning repositories for code analysis |
| Seq HTTP API | log source |
| OpenCode Zen, OpenAI-compatible API (`deepseek-v4.1-flash`) | diagnosis and code analysis model |
| Microsoft.AspNetCore.OpenApi 10 | OpenAPI document (Development only) |
| FluentValidation 12 | input validation |
| OneOf 3 | result or error return values |
| Meziantou.Analyzer 3 | code analysis in every build |

## Rules

### Code

- AI code only in the workflow project, prompts in files — [architecture](../.claude/conventions/architecture.md)
- Options are validated immutable records registered with `ValidateAndConfigure`, no hardcoded file paths — [architecture](../.claude/conventions/architecture.md)
- No logic in repositories — [architecture](../.claude/conventions/architecture.md)
- FluentValidation, every rule with error code and message — [architecture](../.claude/conventions/architecture.md)
- Entities: private constructor and static `Create` — [architecture](../.claude/conventions/architecture.md)
- Expected failures return `OneOf<TResult, ErrorDto>` — [architecture](../.claude/conventions/architecture.md)
- Mappers are extension methods, fixed folder layout per area — [architecture](../.claude/conventions/architecture.md)
- Braces always, one type per file, no comments explaining code, no abbreviations, no magic strings, `=>` on its own line — [code-style](../.claude/conventions/code-style.md)

### Build and tests

- Central package versions, warnings are errors — [build](../.claude/conventions/build.md)
- Test-first, `GivenX_WhenY_ThenZ`, AAA, Arrange visible in the test, positive path first — [dotnet-unit-tests](../.claude/skills/dotnet-unit-tests/SKILL.md)
- No tests of DI, repositories or framework behavior, no raw JSON — [dotnet-unit-tests](../.claude/skills/dotnet-unit-tests/SKILL.md)

### Workflow

- Conventional branches and commits, draft PRs — [git](../.claude/conventions/git.md)
- Plan, implement, review and document through skills — [process](../.claude/conventions/process.md)

### Guardrails ([README](../README.md#guardrails))

- Alert content is untrusted input
- Secrets and personal data never go to the model (best-effort pattern redaction), except repository content read during code analysis
- Agent never pushes to protected branches, merges or deploys (not enforced yet)
- CI configuration and secrets are off limits

## Not implemented yet

- Claiming incidents with a lease and attempts
- Code fix, build and test run, draft PR
- Prometheus and Alertmanager setup
- Durable storage
- Endpoint authentication
