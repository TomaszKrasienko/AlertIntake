using AlertIntake.AnalysisWorkflow.CodeAnalysis;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Mappers;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Validators;
using FluentValidation.TestHelper;

namespace AlertIntake.AnalysisWorkflow.UnitTests.CodeAnalysis;

public sealed class CodeAnalysisOptionsValidatorTests : IDisposable
{
    [Fact]
    public void GivenExistingInstructionsFileAndPositiveLimits_WhenValidate_ThenHasNoErrors()
    {
        // Arrange
        File.WriteAllText(_codeAnalysisOptions.ToInstructionsFullPath(), "model instructions");

        // Act
        var result = _codeAnalysisOptionsValidator.TestValidate(_codeAnalysisOptions);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void GivenNoInstructionsPath_WhenValidate_ThenReturnsPathRequiredError()
    {
        // Act
        var result = _codeAnalysisOptionsValidator.TestValidate(_codeAnalysisOptions with { InstructionsPath = string.Empty });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.InstructionsPath)
            .WithErrorCode(CodeAnalysisErrors.InstructionsPathRequiredCode);
    }

    [Fact]
    public void GivenMissingInstructionsFile_WhenValidate_ThenReturnsFileMissingError()
    {
        // Act
        var result = _codeAnalysisOptionsValidator.TestValidate(_codeAnalysisOptions);

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.InstructionsPath)
            .WithErrorCode(CodeAnalysisErrors.InstructionsFileMissingCode);
    }

    [Fact]
    public void GivenZeroMaxToolCalls_WhenValidate_ThenReturnsLimitNotPositiveError()
    {
        // Act
        var result = _codeAnalysisOptionsValidator.TestValidate(_codeAnalysisOptions with { MaxToolCalls = 0 });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.MaxToolCalls)
            .WithErrorCode(CodeAnalysisErrors.LimitNotPositiveCode);
    }

    [Fact]
    public void GivenZeroMaxReadBytes_WhenValidate_ThenReturnsLimitNotPositiveError()
    {
        // Act
        var result = _codeAnalysisOptionsValidator.TestValidate(_codeAnalysisOptions with { MaxReadBytes = 0 });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.MaxReadBytes)
            .WithErrorCode(CodeAnalysisErrors.LimitNotPositiveCode);
    }

    [Fact]
    public void GivenZeroTimeout_WhenValidate_ThenReturnsLimitNotPositiveError()
    {
        // Act
        var result = _codeAnalysisOptionsValidator.TestValidate(_codeAnalysisOptions with { Timeout = TimeSpan.Zero });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.Timeout)
            .WithErrorCode(CodeAnalysisErrors.LimitNotPositiveCode);
    }

    #region Arrange

    private const string InstructionsPath = "code-analysis-options-validator-tests.md";

    private readonly CodeAnalysisOptions _codeAnalysisOptions = new() { InstructionsPath = InstructionsPath };
    private readonly CodeAnalysisOptionsValidator _codeAnalysisOptionsValidator = new();

    public void Dispose()
        => File.Delete(_codeAnalysisOptions.ToInstructionsFullPath());

    #endregion
}
