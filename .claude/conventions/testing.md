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

## Test naming: Given_When_Then

Name unit test methods `Given_<state>_When_<action>_Then_<result>`.

**Why:** Each name reads as a specification of one behavior.
**How to apply:** e.g. `Given_expired_lease_When_claim_Then_returns_incident`. Test classes are named `<ClassUnderTest>Tests`.
