namespace AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.DTOs;

public sealed record ChatCompletionRequestDto(string Model, IReadOnlyList<ChatMessageDto> Messages);
