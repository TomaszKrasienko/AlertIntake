# AlertIntake — as is

- Receives Alertmanager alerts and stores them as incidents in memory, with no analysis yet
- Verified at: `5aaa7ca`

## Use cases

| Use case | Trigger | Diagram |
|---|---|---|
| Receive Alertmanager alerts | `POST /alerts/alertmanager` | [flow](flow.md#receive-alertmanager-alerts) |

## Stack

| What | Used for |
|---|---|
| .NET 10 (`net10.0`) | all projects |
| ASP.NET Core Minimal API | alert endpoint |
| Microsoft.AspNetCore.OpenApi 10 | OpenAPI document (Development only) |
| FluentValidation 12 | input validation |
| OneOf 3 | result or error return values |
| Meziantou.Analyzer 3 | code analysis in every build |

## Rules

### Code

- No logic in repositories — [architecture](../.claude/conventions/architecture.md)
- FluentValidation, every rule with error code and message — [architecture](../.claude/conventions/architecture.md)
- Entities: private constructor and static `Create` — [architecture](../.claude/conventions/architecture.md)
- Expected failures return `OneOf<TResult, ErrorDto>` — [architecture](../.claude/conventions/architecture.md)
- Mappers are extension methods, fixed folder layout per area — [architecture](../.claude/conventions/architecture.md)
- Braces always, one type per file — [code-style](../.claude/conventions/code-style.md)

### Build and tests

- Central package versions, warnings are errors — [build](../.claude/conventions/build.md)
- Test-first, `GivenX_WhenY_ThenZ`, AAA — [testing](../.claude/conventions/testing.md)
- No tests of DI, repositories or framework behavior, no raw JSON — [testing](../.claude/conventions/testing.md)

### Workflow

- Conventional branches and commits, draft PRs — [git](../.claude/conventions/git.md)
- Plan, implement, review and document through skills — [process](../.claude/conventions/process.md)

### Guardrails ([README](../README.md#guardrails))

- Alert content is untrusted input
- Secrets and personal data never go to the model (not enforced yet)
- Agent never pushes to protected branches, merges or deploys (not enforced yet)
- CI configuration and secrets are off limits

## Not implemented yet

- Worker that claims incidents
- Analysis workflow (`AlertIntake.AnalysisWorkflow` is an empty project)
- Diagnosis, code fix, build and test run, draft PR
- Prometheus and Alertmanager setup
- Durable storage
- Endpoint authentication
