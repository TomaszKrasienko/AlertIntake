using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.DTOs;
using AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.Mappers;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Models;

public sealed class OpenAiCompatibleMappingExtensionsTests
{
    [Fact]
    public void GivenPrompt_WhenToChatRequest_ThenSystemAndUserMessagesWithModelName()
    {
        // Arrange
        var prompt = new ModelPromptDto("do this", "with that");

        // Act
        var request = prompt.ToChatRequest("glm-5.3-flash");

        // Assert
        request.Model.ShouldBe("glm-5.3-flash");
        request.Messages.ShouldBe([new ChatMessageDto("system", "do this"), new ChatMessageDto("user", "with that")]);
    }

    [Fact]
    public void GivenResponseWithContent_WhenToModelReply_ThenReplyText()
    {
        // Arrange
        var response = CreateResponseWithContent("the answer");

        // Act
        var result = response.ToModelReply();

        // Assert
        result.AsT0.ShouldBe(new ModelReplyDto("the answer"));
    }

    [Theory]
    [MemberData(nameof(EmptyResponses))]
    public void GivenEmptyResponse_WhenToModelReply_ThenModelUnavailableError(ChatCompletionResponseDto response)
    {
        // Act
        var result = response.ToModelReply();

        // Assert
        result.AsT1.Code.ShouldBe(DiagnosisErrors.ModelUnavailableCode);
    }

    #region Arrange

    public static TheoryData<ChatCompletionResponseDto> EmptyResponses { get; } = new()
    {
        new ChatCompletionResponseDto(null),
        new ChatCompletionResponseDto([]),
        new ChatCompletionResponseDto([new ChatChoiceDto(null)]),
        CreateResponseWithContent("  "),
    };

    private static ChatCompletionResponseDto CreateResponseWithContent(string content)
        => new([new ChatChoiceDto(new ChatMessageDto("assistant", content))]);

    #endregion
}
