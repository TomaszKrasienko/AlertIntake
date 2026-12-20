using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.Mappers;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services.Implementations;
using Microsoft.Extensions.Options;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Diagnoses;

public sealed class DiagnosisInstructionsProviderTests : IDisposable
{
    [Fact]
    public void GivenInstructionsFile_WhenGet_ThenReturnsFileContent()
    {
        // Arrange
        CreateFile("model instructions");

        // Act
        var instructions = _diagnosisInstructionsProvider.Get();

        // Assert
        instructions.ShouldBe("model instructions");
    }

    #region Arrange

    private const string InstructionsPath = "diagnosis-instructions-provider-tests.md";

    private readonly DiagnosisOptions _diagnosisOptions = new() { InstructionsPath = InstructionsPath };
    private readonly DiagnosisInstructionsProvider _diagnosisInstructionsProvider;

    public DiagnosisInstructionsProviderTests()
    {
        _diagnosisInstructionsProvider = new DiagnosisInstructionsProvider(Options.Create(_diagnosisOptions));
    }

    private void CreateFile(string content)
        => File.WriteAllText(_diagnosisOptions.ToInstructionsFullPath(), content);

    public void Dispose()
        => File.Delete(_diagnosisOptions.ToInstructionsFullPath());

    #endregion
}
