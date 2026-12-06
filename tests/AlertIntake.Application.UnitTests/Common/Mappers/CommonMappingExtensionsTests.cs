using AlertIntake.Application.Common.Mappers;
using FluentValidation.Results;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Common.Mappers;

public sealed class CommonMappingExtensionsTests
{
    [Fact]
    public void GivenValidationFailures_WhenToErrorDto_ThenSetsCodeAndMessage()
    {
        // Arrange
        var validation = new ValidationResult([new ValidationFailure("Alerts[0].Fingerprint", "Fingerprint is required.")]);

        // Act
        var error = validation.ToErrorDto(Code, Message);

        // Assert
        error.Code.ShouldBe(Code);
        error.Message.ShouldBe(Message);
    }

    [Fact]
    public void GivenFailuresForSameProperty_WhenToErrorDto_ThenGroupsMessagesByProperty()
    {
        // Arrange
        var validation = new ValidationResult(
        [
            new ValidationFailure("Alerts[0].Fingerprint", "Fingerprint is required."),
            new ValidationFailure("Alerts[0].Fingerprint", "Fingerprint is too long."),
            new ValidationFailure("Alerts", "A batch may contain at most 500 alerts."),
        ]);

        // Act
        var error = validation.ToErrorDto(Code, Message);

        // Assert
        error.Details.Count.ShouldBe(2);
        error.Details["Alerts[0].Fingerprint"].ShouldBe(["Fingerprint is required.", "Fingerprint is too long."]);
        error.Details["Alerts"].ShouldBe(["A batch may contain at most 500 alerts."]);
    }

    #region Arrange

    private const string Code = "test.code";
    private const string Message = "Test message.";

    #endregion
}
