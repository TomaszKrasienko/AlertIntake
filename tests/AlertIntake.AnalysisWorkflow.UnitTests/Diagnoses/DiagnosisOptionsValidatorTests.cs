using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.Mappers;
using AlertIntake.AnalysisWorkflow.Diagnoses.Validators;
using FluentValidation.TestHelper;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Diagnoses;

public sealed class DiagnosisOptionsValidatorTests : IDisposable
{
    [Fact]
    public void GivenExistingInstructionsFile_WhenValidate_ThenNoErrors()
    {
        // Arrange
        File.WriteAllText(_diagnosisOptions.ToInstructionsFullPath(), "model instructions");

        // Act
        var result = _diagnosisOptionsValidator.TestValidate(_diagnosisOptions);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void GivenNoPath_WhenValidate_ThenPathRequiredError()
    {
        // Act
        var result = _diagnosisOptionsValidator.TestValidate(new DiagnosisOptions { InstructionsPath = string.Empty });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.InstructionsPath)
            .WithErrorCode(DiagnosisErrors.InstructionsPathRequiredCode);
    }

    [Fact]
    public void GivenMissingFile_WhenValidate_ThenFileMissingError()
    {
        // Act
        var result = _diagnosisOptionsValidator.TestValidate(_diagnosisOptions);

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.InstructionsPath)
            .WithErrorCode(DiagnosisErrors.InstructionsFileMissingCode);
    }

    #region Arrange

    private const string InstructionsPath = "diagnosis-options-validator-tests.md";

    private readonly DiagnosisOptions _diagnosisOptions = new() { InstructionsPath = InstructionsPath };
    private readonly DiagnosisOptionsValidator _diagnosisOptionsValidator = new();

    public void Dispose()
        => File.Delete(_diagnosisOptions.ToInstructionsFullPath());

    #endregion
}
