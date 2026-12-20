using AlertIntake.AnalysisWorkflow.Models;
using AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible;
using AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.Validators;
using FluentValidation.TestHelper;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Models;

public sealed class ModelOptionsValidatorTests
{
    [Fact]
    public void GivenValidOptions_WhenValidate_ThenNoErrors()
    {
        // Act
        var result = _modelOptionsValidator.TestValidate(ValidOptions);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("provider.test/v1")]
    [InlineData("/v1")]
    public void GivenInvalidBaseUrl_WhenValidate_ThenBaseUrlError(string baseUrl)
    {
        // Act
        var result = _modelOptionsValidator.TestValidate(ValidOptions with { BaseUrl = baseUrl });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.BaseUrl).WithErrorCode(ModelErrors.BaseUrlInvalidCode);
    }

    [Fact]
    public void GivenNoName_WhenValidate_ThenNameError()
    {
        // Act
        var result = _modelOptionsValidator.TestValidate(ValidOptions with { Name = string.Empty });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.Name).WithErrorCode(ModelErrors.NameRequiredCode);
    }

    #region Arrange

    private static readonly ModelOptions ValidOptions = new() { BaseUrl = "https://provider.test/v1/", Name = "model" };
    private readonly ModelOptionsValidator _modelOptionsValidator = new();

    #endregion
}
