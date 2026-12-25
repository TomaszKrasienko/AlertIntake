namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.DTOs;

public sealed record CodeAnalysisAnswerDto(string? Outcome, string? Description, IReadOnlyList<CodeLocationAnswerDto?>? Files);
