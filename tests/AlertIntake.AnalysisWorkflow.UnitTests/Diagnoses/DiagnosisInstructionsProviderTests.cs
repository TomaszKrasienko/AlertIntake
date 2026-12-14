using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.Enums;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services.Implementations;
using Microsoft.Extensions.Options;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Diagnoses;

public sealed class DiagnosisInstructionsProviderTests
{
    [Fact]
    public void GivenShippedFile_WhenGet_ThenNamesEveryOutcome()
    {
        // Act
        var instructions = Provider("Diagnoses/Prompts/diagnosis.md").Get();

        // Assert
        foreach (var outcome in Enum.GetNames<DiagnosisOutcome>())
        {
            instructions.ShouldContain($"\"{outcome}\"");
        }
    }

    [Fact]
    public void GivenOtherPath_WhenGet_ThenTextOfThatFile()
    {
        // Arrange
        var path = Path.GetTempFileName();
        File.WriteAllText(path, "other instructions");

        // Act
        var instructions = Provider(path).Get();

        // Assert
        instructions.ShouldBe("other instructions");
        File.Delete(path);
    }

    #region Arrange

    private static DiagnosisInstructionsProvider Provider(string path) =>
        new(Options.Create(new DiagnosisOptions { InstructionsPath = path }));

    #endregion
}
