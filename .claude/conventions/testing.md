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
