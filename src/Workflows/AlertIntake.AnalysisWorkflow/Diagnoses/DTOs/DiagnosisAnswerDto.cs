namespace AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;

/// <summary>The JSON object the model is asked for, before validation.</summary>
public sealed record DiagnosisAnswerDto(string? Outcome, string? Cause);
