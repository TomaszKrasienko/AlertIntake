# Approach

## Test-first

Write failing unit tests for the expected behavior, then the code that makes them pass, so that behavior is specified before code exists. In `PLAN.md` the first step of each feature or slice is its unit tests.

A red run must fail because behavior is missing. A compile error or a wrong setup is not a valid red run.

## What to test

| Unit | Test class | What is tested |
| --- | --- | --- |
| Service with logic | `<Service>Tests` | its rules; dependencies are substituted, including `IValidator<T>` |
| Validator | `<Validator>Tests` | every rule, by error code |
| Entity | `<Entity>Tests` | creation and state changes |
| Mapper with logic | `<Area>MappingExtensionsTests` | mapping decisions |

Mappers in a project without a unit test project are covered by its integration tests.

## What not to test

Integration tests cover only our own behavior too: status codes our code decides, persistence, error codes and mappings.

| Do not unit test | Why | Instead |
| --- | --- | --- |
| DI registration (e.g. `AddApplication`) | configuration, not logic | build or integration test |
| Repositories (`[ExcludeFromCodeCoverage]`) | no logic by design | test the service, substitute the repository |
| Framework behavior (JSON binding, malformed JSON, enum parsing, routing) | tested by its authors | test only our status codes, error codes, mappings |
| HTTP client services (e.g. `SeqLogSource`) | a stubbed handler only checks our assumptions | integration test; move logic into a mapper or pure class and unit test that |
| Simple queries (fetch, map, return) | only verifies the mock setup | integration test; unit test filtering, ordering, not-found handling |
| Shipped content (e.g. a shipped file names every enum value) | not behavior | nothing |
| `null!` passed to non-nullable parameters | the compiler rejects it | nothing |
| Empty strings passed to entities | entities do not guard them | validator tests |

Do not write `HttpMessageHandler` stubs to unit test a client.

## Order and number of tests

The positive path comes first, then negative cases in the order the code runs them. No test that only repeats covered behavior.

Example for a mapper: JSON reply (positive), known outcome (positive), unreadable reply, unknown outcome, maximum length.
