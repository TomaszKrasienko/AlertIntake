using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.DTOs;
using AlertIntake.Application.Common;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.Mappers;

public static class OpenAiCompatibleMappingExtensions
{
    private const string SystemRole = "system";
    private const string UserRole = "user";
    private const string EmptyAnswerMessage = "Model provider returned an empty answer.";

    public static ChatCompletionRequestDto ToChatRequest(this ModelPromptDto prompt, string model)
        => new(model, [new ChatMessageDto(SystemRole, prompt.Instructions), new ChatMessageDto(UserRole, prompt.Input)]);

    public static OneOf<ModelReplyDto, ErrorDto> ToModelReply(this ChatCompletionResponseDto response)
    {
        var content = response.Choices is [var choice, ..] ? choice.Message?.Content : null;
        if (string.IsNullOrWhiteSpace(content))
        {
            return new ErrorDto(DiagnosisErrors.ModelUnavailableCode, "Model provider returned an empty answer.",
                new Dictionary<string, string[]>(StringComparer.Ordinal));
        }

        return new ModelReplyDto(content);
    }
}
