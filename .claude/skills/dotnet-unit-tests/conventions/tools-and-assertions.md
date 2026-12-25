# Tools and assertions

## Stack

xUnit (`[Fact]`, `[Theory]`), Shouldly, NSubstitute. No xUnit `Assert.*`, FluentAssertions or Moq: one consistent stack, free of the licensing issues of FluentAssertions v8+ and Moq's SponsorLink history.

```csharp
result.ShouldBe(expected);
command.Arguments.ShouldBe(["clone", "--depth", "1"]);
```

## Substitutes

```csharp
var clock = Substitute.For<TimeProvider>();
clock.GetUtcNow().Returns(Now);

_evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>())
    .ThrowsAsync(new InvalidOperationException("boom"));

_queue.Received(1).Enqueue(incidentId);
_queue.DidNotReceive().Enqueue(Arg.Any<Guid>());

Received.InOrder(() =>
{
    _ = _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>());
    _ = _diagnosisService.DiagnoseAsync(_incidentId, Arg.Any<CancellationToken>());
});
```

`ThrowsAsync` needs `using NSubstitute.ExceptionExtensions;`. Loggers that are not asserted: `NullLogger<T>.Instance`.

## Exceptions: `Record`, never `ShouldThrow`

```csharp
// Act
var exception = await Record.ExceptionAsync(() => _analysisRunner.RunAsync(_incidentId, CancellationToken.None));

// Assert
exception.ShouldBeOfType<InvalidOperationException>();
```

Use `Record.Exception` for synchronous code. The action stays in `// Act` and the check in `// Assert`.

## Expected failures: `OneOf<TResult, ErrorDto>`

Expected failures are returned, not thrown. Assert on the returned branch and the error code constant.

```csharp
result.IsT1.ShouldBeTrue();
result.AsT1.Code.ShouldBe(AlertErrors.InvalidBatchCode);
```

## Validators: `FluentValidation.TestHelper`

Assert the error code from the `<Area>Errors` class.

```csharp
var result = _sourceCodeOptionsValidator.TestValidate(options);

result.ShouldHaveValidationErrorFor(value => value.WorkingDirectory)
    .WithErrorCode(SourceCodeOptionsErrors.WorkingDirectoryRequiredCode);
```

```csharp
result.ShouldNotHaveAnyValidationErrors();
```

## Several inputs, one behavior: `[Theory]`

```csharp
[Theory]
[InlineData("../other")]
[InlineData("/etc")]
public void GivenSubdirectoryOutsideRepository_WhenValidate_ThenReturnsError(string subdirectory)
```

## No raw JSON

Never write JSON strings or assert on JSON text. Build bodies from typed objects (an existing DTO or a private record), serialize them, and deserialize before asserting. Raw JSON is brittle and hides typos in property names.

```csharp
var content = JsonSerializer.Serialize(new ProblemBody("incidents.not_found"));

var request = JsonSerializer.Deserialize<AlertmanagerWebhookRequestDto>(body, JsonSerializerOptions.Web);
request.ShouldNotBeNull().Alerts.ShouldNotBeNull();
```

`ProblemBody` is a `private sealed record` in `#region Arrange`.

## Untrusted input and secrets

Alert content and logs are untrusted input. Use made-up values in test data, never real secrets or personal data.
