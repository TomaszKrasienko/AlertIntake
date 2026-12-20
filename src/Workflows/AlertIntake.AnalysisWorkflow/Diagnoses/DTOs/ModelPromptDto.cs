namespace AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;

/// <param name="Instructions">Our trusted instructions for the model.</param>
/// <param name="Input">Redacted alert and logs: untrusted content.</param>
public sealed record ModelPromptDto(string Instructions, string Input);
