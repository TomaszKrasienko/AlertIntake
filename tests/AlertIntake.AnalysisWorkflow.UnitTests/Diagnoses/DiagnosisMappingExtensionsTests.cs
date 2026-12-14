using System.Text.Json;
using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.AnalysisWorkflow.Diagnoses.Enums;
using AlertIntake.AnalysisWorkflow.Diagnoses.Mappers;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Diagnoses;

public sealed class DiagnosisMappingExtensionsTests
{
    [Theory]
    [InlineData("Diagnosed", DiagnosisOutcome.Diagnosed)]
    [InlineData("NeedsSourceCode", DiagnosisOutcome.NeedsSourceCode)]
    [InlineData("needshuman", DiagnosisOutcome.NeedsHuman)]
    public void GivenKnownOutcome_WhenToDiagnosis_ThenDiagnosis(string outcome, DiagnosisOutcome expected)
    {
        // Arrange
        var reply = Reply(outcome, "Database pool exhausted.");

        // Act
        var result = reply.ToDiagnosis();

        // Assert
        result.AsT0.ShouldBe(new DiagnosisDto(expected, "Database pool exhausted."));
    }

    [Theory]
    [InlineData("Open")]
    [InlineData("1")]
    [InlineData("")]
    public void GivenUnknownOutcome_WhenToDiagnosis_ThenUnreadableError(string outcome)
    {
        // Act
        var result = Reply(outcome, "cause").ToDiagnosis();

        // Assert
        result.AsT1.Code.ShouldBe(DiagnosisErrors.UnreadableAnswerCode);
    }

    [Fact]
    public void GivenFencedReply_WhenToDiagnosis_ThenDiagnosis()
    {
        // Arrange
        var reply = new ModelReplyDto($"```json\n{Reply("Diagnosed", "cause").Text}\n```");

        // Act
        var result = reply.ToDiagnosis();

        // Assert
        result.AsT0.Cause.ShouldBe("cause");
    }

    [Theory]
    [InlineData("The database is down.")]
    [InlineData("} nothing {")]
    [InlineData("{ not json }")]
    public void GivenPlainText_WhenToDiagnosis_ThenUnreadableError(string text)
    {
        // Act
        var result = new ModelReplyDto(text).ToDiagnosis();

        // Assert
        result.AsT1.Code.ShouldBe(DiagnosisErrors.UnreadableAnswerCode);
    }

    [Fact]
    public void GivenBlankCause_WhenToDiagnosis_ThenUnreadableError()
    {
        // Act
        var result = Reply("Diagnosed", "  ").ToDiagnosis();

        // Assert
        result.AsT1.Code.ShouldBe(DiagnosisErrors.UnreadableAnswerCode);
    }

    [Fact]
    public void GivenLongCause_WhenToDiagnosis_ThenCutToLimit()
    {
        // Act
        var result = Reply("Diagnosed", new string('x', 3000)).ToDiagnosis();

        // Assert
        result.AsT0.Cause.Length.ShouldBe(2000);
    }

    #region Arrange

    private static ModelReplyDto Reply(string outcome, string cause) =>
        new(JsonSerializer.Serialize(new Answer(outcome, cause), JsonSerializerOptions.Web));

    private sealed record Answer(string Outcome, string Cause);

    #endregion
}
