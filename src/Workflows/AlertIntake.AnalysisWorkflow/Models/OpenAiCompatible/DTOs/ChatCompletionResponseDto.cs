namespace AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.DTOs;

public sealed record ChatCompletionResponseDto(IReadOnlyList<ChatChoiceDto>? Choices);
