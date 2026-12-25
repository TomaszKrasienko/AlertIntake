using System.Text.Json;
using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.AnalysisWorkflow.Diagnoses.Enums;
using AlertIntake.AnalysisWorkflow.Diagnoses.Mappers;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Diagnoses;

public sealed class DiagnosisMappingExtensionsTests
{
    [Fact]
    public void GivenJsonFormattedReply_WhenToDiagnosis_ThenReturnsDiagnosisWithOutcomeAndCause()
    {
        // Arrange
        var reply = CreateReplyWithJsonAnswer("Diagnosed", "Database pool exhausted.");

        // Act
        var result = reply.ToDiagnosis();

        // Assert
        result.AsT0.ShouldBe(new DiagnosisDto(DiagnosisOutcome.Diagnosed, "Database pool exhausted."));
    }

    [Theory]
    [InlineData("Diagnosed", DiagnosisOutcome.Diagnosed)]
    [InlineData("NeedsSourceCode", DiagnosisOutcome.NeedsSourceCode)]
    [InlineData("needshuman", DiagnosisOutcome.NeedsHuman)]
    public void GivenKnownOutcome_WhenToDiagnosis_ThenReturnsParsedOutcomeAndTrimmedCause(string outcome, DiagnosisOutcome expected)
    {
        // Arrange
        var reply = CreateReplyWithJsonAnswer(outcome, "  Database pool exhausted.  ");

        // Act
        var result = reply.ToDiagnosis();

        // Assert
        result.AsT0.ShouldBe(new DiagnosisDto(expected, "Database pool exhausted."));
    }

    [Fact]
    public void GivenReplyWrappedInCodeFence_WhenToDiagnosis_ThenReturnsDiagnosis()
    {
        // Arrange
        var reply = new ModelReplyDto($"```json\n{CreateReplyWithJsonAnswer("Diagnosed", "cause").Text}\n```");

        // Act
        var result = reply.ToDiagnosis();

        // Assert
        result.AsT0.Cause.ShouldBe("cause");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("The database is down.")]
    [InlineData("} nothing {")]
    [InlineData("{ not json }")]
    public void GivenBadFormattedReply_WhenToDiagnosis_ThenUnreadableError(string text)
    {
        // Arrange
        var reply = new ModelReplyDto(text);

        // Act
        var result = reply.ToDiagnosis();

        // Assert
        result.AsT1.Code.ShouldBe(DiagnosisErrors.UnreadableAnswerCode);
    }

    [Theory]
    [InlineData("Open")]
    [InlineData("1")]
    [InlineData("")]
    [InlineData(null)]
    public void GivenUnknownOutcome_WhenToDiagnosis_ThenUnreadableError(string? outcome)
    {
        // Arrange
        var reply = CreateReplyWithJsonAnswer(outcome, "cause");

        // Act
        var result = reply.ToDiagnosis();

        // Assert
        result.AsT1.Code.ShouldBe(DiagnosisErrors.UnreadableAnswerCode);
    }

    [Theory]
    [InlineData("  ")]
    [InlineData("")]
    [InlineData(null)]
    public void GivenBlankCause_WhenToDiagnosis_ThenUnreadableError(string? cause)
    {
        // Arrange
        var reply = CreateReplyWithJsonAnswer("Diagnosed", cause);

        // Act
        var result = reply.ToDiagnosis();

        // Assert
        result.AsT1.Code.ShouldBe(DiagnosisErrors.UnreadableAnswerCode);
    }

    [Fact]
    public void GivenTooLongCause_WhenToDiagnosis_ThenCauseCutToMaxLength()
    {
        // Arrange
        var reply = CreateReplyWithJsonAnswer("Diagnosed", new string('x', 3000));

        // Act
        var result = reply.ToDiagnosis();

        // Assert
        result.AsT0.Cause.Length.ShouldBe(2000);
    }

    #region Arrange

    private static ModelReplyDto CreateReplyWithJsonAnswer(string? outcome, string? cause)
        => new(JsonSerializer.Serialize(new Answer(outcome, cause), JsonSerializerOptions.Web));

    private sealed record Answer(string? Outcome, string? Cause);

    #endregion
}
