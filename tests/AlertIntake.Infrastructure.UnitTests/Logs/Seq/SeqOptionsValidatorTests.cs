using AlertIntake.Infrastructure.Logs.Seq;
using AlertIntake.Infrastructure.Logs.Seq.Validators;
using FluentValidation.TestHelper;

namespace AlertIntake.Infrastructure.UnitTests.Logs.Seq;

public sealed class SeqOptionsValidatorTests
{
    [Fact]
    public void GivenValidOptions_WhenValidate_ThenNoErrors()
    {
        // Act
        var result = _seqOptionsValidator.TestValidate(ValidOptions);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("seq:5341")]
    public void GivenInvalidBaseUrl_WhenValidate_ThenBaseUrlError(string baseUrl)
    {
        // Act
        var result = _seqOptionsValidator.TestValidate(ValidOptions with { BaseUrl = baseUrl });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.BaseUrl).WithErrorCode(SeqErrors.BaseUrlInvalidCode);
    }

    [Fact]
    public void GivenNoPropertyNames_WhenValidate_ThenPropertyErrors()
    {
        // Act
        var result = _seqOptionsValidator.TestValidate(ValidOptions with { ServiceProperty = string.Empty, EnvironmentProperty = string.Empty });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.ServiceProperty).WithErrorCode(SeqErrors.PropertyRequiredCode);
        result.ShouldHaveValidationErrorFor(options => options.EnvironmentProperty).WithErrorCode(SeqErrors.PropertyRequiredCode);
    }

    #region Arrange

    private static readonly SeqOptions ValidOptions = new() { BaseUrl = "http://seq.test:5341/" };
    private readonly SeqOptionsValidator _seqOptionsValidator = new();

    #endregion
}
