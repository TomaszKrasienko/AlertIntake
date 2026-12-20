# Testing

## Start with unit tests (test-first)

Implement every feature test-first: write failing unit tests for the expected behavior, then write the code that makes them pass.

**Why:** The user wants tests to drive the implementation, so behavior is specified before code exists.
**How to apply:** In plans (`PLAN.md`) and implementation, the first step of each feature or slice is its unit tests; production code comes only after them.

## Test stack: xUnit, Shouldly, NSubstitute

Write tests with xUnit (`[Fact]`, `[Theory]`), assert with Shouldly (`result.ShouldBe(...)`), and mock dependencies with NSubstitute (`Substitute.For<T>()`).

**Why:** One consistent stack; Shouldly and NSubstitute are free of licensing issues (unlike FluentAssertions v8+ and Moq's SponsorLink history).
**How to apply:** Do not use xUnit `Assert.*`, FluentAssertions or Moq. Example:

```csharp
var clock = Substitute.For<TimeProvider>();
result.ShouldBe(expected);
```

## Test naming: GivenX_WhenY_ThenZ

Name test methods `Given<State>_When<Action>_Then<Result>`: three PascalCase segments separated by single underscores.

**Why:** Each name reads as a specification of one behavior.
**How to apply:** e.g. `GivenExpiredLease_WhenClaim_ThenReturnsIncident`, `GivenFiringAlerts_WhenIntake_ThenCreatesIncidentPerAlert`. Test classes are named `<ClassUnderTest>Tests`.

## Test class layout: AAA and an Arrange region

Put shared test setup (substitutes, fixed values, the system under test, constructor) in a `#region Arrange` at the bottom of the test class. Every test method has explicit `// Arrange`, `// Act` and `// Assert` sections.

**Why:** Test methods read top-down as specifications; plumbing stays out of the way.
**How to apply:** Fields and the constructor live inside `#region Arrange ... #endregion` after the last test. A section with nothing to do may be omitted (e.g. no `// Arrange` when shared setup is enough), but `// Act` and `// Assert` are always separate.

## Do not unit test DI registration

Do not write unit tests for dependency injection registration (e.g. `AddApplication`).

**Why:** Registration is configuration, not business logic; it is exercised when the app or integration tests start.
**How to apply:** Plans and implementations skip DI tests; verify registration through a build or an integration test instead.

## Repositories are not unit tested

Repositories are not unit tested; they are marked `[ExcludeFromCodeCoverage]` (see `architecture.md`).

**Why:** They contain no logic by design, so unit tests would only test the storage library.
**How to apply:** Test the logic in services, with repositories substituted by NSubstitute.

## Do not test framework behavior

Do not write tests for behavior the framework provides (e.g. ASP.NET Core JSON binding, malformed JSON, enum parsing, routing). Integration tests cover only our own behavior: status codes our code decides, persistence, error codes and mappings.

**Why:** Framework behavior is tested by its authors; such tests add noise and slow the suite without protecting our code.
**How to apply:** e.g. test that an empty fingerprint returns `400` with `code = alerts.invalid_batch` (our validation and mapping), not that `{ not json` returns `400`.

## No raw JSON in tests

Never write raw JSON strings in tests. Build request and response bodies from typed objects (an existing DTO or a private record in the test class) and serialize them. Do not assert on serialized JSON text (e.g. `ShouldContain` on a body); deserialize it and assert on typed values.

**Why:** Raw JSON and string assertions are brittle (formatting, property order, escaping) and hide typos in property names; typed objects keep tests refactor-safe and readable.
**How to apply:** e.g. a stub returning problem details uses `JsonSerializer.Serialize(new ProblemBody(...))` with a `private sealed record ProblemBody(...)` in `#region Arrange`; a test checking a sent request body does `JsonSerializer.Deserialize<AlertmanagerWebhookRequestDto>(body, JsonSerializerOptions.Web)` and asserts on its properties.

## Test exceptions with Record

Capture thrown exceptions with xUnit `Record` in `// Act` and assert on the result with Shouldly in `// Assert`: `Record.ExceptionAsync` for async code, `Record.Exception` for sync code. Do not use `ShouldThrow` / `ShouldThrowAsync`.

**Why:** The action runs in `// Act` and the check stays in `// Assert`, so the AAA sections stay true.
**How to apply:**

```csharp
// Act
var exception = await Record.ExceptionAsync(() => _analysisRunner.RunAsync(id, CancellationToken.None));

// Assert
exception.ShouldBeOfType<InvalidOperationException>();
```

## Do not unit test HTTP client services

Services that are HTTP clients (e.g. `SeqLogSource`) are not unit tested; they belong to integration tests.

**Why:** A unit test with a stubbed handler only checks our own assumptions about the other system, not the real communication.
**How to apply:** Do not write `HttpMessageHandler` stubs to unit test a client. Keep logic worth a unit test (e.g. building a filter, mapping a response) outside the client, in mappers or other pure classes, and unit test it there.

## Do not unit test simple queries

Do not write unit tests for a query that only fetches from a repository and returns or maps the result; cover it with an integration test.

**Why:** Such a test only verifies the mock setup.
**How to apply:** No unit test for pass-through, field mapping or empty-result cases of a query service. Unit test only real logic in it (e.g. filtering, ordering rules, not-found handling).

## Arrange stays visible in the test

Keep the scenario-specific Arrange in the test method body. Helpers in `#region Arrange` only build shared plumbing and have descriptive names that say what they create (e.g. `CreateReplyWithJsonAnswer`, `CreateFile`), never short names like `Reply` or `Provider`.

**Why:** A reader must see what the test sets up without jumping to private methods.
**How to apply:** Fields, constants and helpers live in `#region Arrange`; the data that makes the scenario distinct is passed or written inline in the test.

## Test scope: positive path first, no excess tests

Every unit under test has a positive-path test first, followed by negative cases in execution order. Do not add tests that only repeat covered behavior or check shipped content (e.g. that a shipped file names every enum value).

**Why:** The happy path documents the behavior and negative cases follow the code's order; extra tests add noise.
**How to apply:** e.g. a mapper gets a JSON-reply positive test, a known-outcome positive test, then unreadable reply, unknown outcome and max-length cases.
