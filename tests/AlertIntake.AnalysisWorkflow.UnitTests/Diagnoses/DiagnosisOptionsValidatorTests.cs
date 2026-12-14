using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.Validators;
using FluentValidation.TestHelper;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Diagnoses;

public sealed class DiagnosisOptionsValidatorTests
{
    [Fact]
    public void GivenShippedFile_WhenValidate_ThenNoErrors()
    {
        // Act
        var result = _sut.TestValidate(new DiagnosisOptions { InstructionsPath = "Diagnoses/Prompts/diagnosis.md" });

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void GivenNoPath_WhenValidate_ThenPathRequiredError()
    {
        // Act
        var result = _sut.TestValidate(new DiagnosisOptions { InstructionsPath = string.Empty });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.InstructionsPath)
            .WithErrorCode(DiagnosisErrors.InstructionsPathRequiredCode);
    }

    [Fact]
    public void GivenMissingFile_WhenValidate_ThenFileMissingError()
    {
        // Act
        var result = _sut.TestValidate(new DiagnosisOptions { InstructionsPath = "no-such-file.md" });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.InstructionsPath)
            .WithErrorCode(DiagnosisErrors.InstructionsFileMissingCode);
    }

    #region Arrange

    private readonly DiagnosisOptionsValidator _sut = new();

    #endregion
}
