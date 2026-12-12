using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.DTOs.Validators;
using FluentValidation.TestHelper;

namespace AlertIntake.Application.UnitTests.Logs;

public sealed class GetLogsValidatorTests
{
    [Fact]
    public void GivenValidRequest_WhenValidate_ThenNoErrors()
    {
        // Act
        var result = _sut.TestValidate(ValidRequest());

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void GivenNoEnvironment_WhenValidate_ThenNoErrors()
    {
        // Arrange
        var request = ValidRequest() with { Environment = null };

        // Act
        var result = _sut.TestValidate(request);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void GivenBlankService_WhenValidate_ThenServiceRequiredError(string service)
    {
        // Arrange
        var request = ValidRequest() with { Service = service };

        // Act
        var result = _sut.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Service)
            .WithErrorCode(LogErrors.ServiceRequiredCode);
    }

    [Theory]
    [InlineData("orders' or 1=1")]
    [InlineData("a b")]
    [InlineData("orders\n")]
    public void GivenServiceWithForbiddenCharacters_WhenValidate_ThenServiceInvalidError(string service)
    {
        // Arrange
        var request = ValidRequest() with { Service = service };

        // Act
        var result = _sut.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Service)
            .WithErrorCode(LogErrors.ServiceInvalidCode);
    }

    [Fact]
    public void GivenEnvironmentWithForbiddenCharacters_WhenValidate_ThenEnvironmentInvalidError()
    {
        // Arrange
        var request = ValidRequest() with { Environment = "staging' or 1=1" };

        // Act
        var result = _sut.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Environment)
            .WithErrorCode(LogErrors.EnvironmentInvalidCode);
    }

    [Fact]
    public void GivenDefaultMoment_WhenValidate_ThenMomentRequiredError()
    {
        // Arrange
        var request = ValidRequest() with { At = default };

        // Act
        var result = _sut.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.At)
            .WithErrorCode(LogErrors.MomentRequiredCode);
    }

    #region Arrange

    private readonly GetLogsValidator _sut = new();

    private static GetLogsDto ValidRequest() =>
        new("orders-api.v1", "staging", new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero));

    #endregion
}
