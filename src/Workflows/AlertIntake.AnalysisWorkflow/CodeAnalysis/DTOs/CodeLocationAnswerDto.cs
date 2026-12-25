namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.DTOs;

public sealed record CodeLocationAnswerDto(string? Path, int StartLine, int EndLine);
