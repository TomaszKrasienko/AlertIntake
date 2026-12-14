namespace AlertIntake.AnalysisWorkflow.Diagnoses;

public sealed record DiagnosisOptions
{
    public const string SectionName = "Diagnosis";

    /// <summary>File with the model instructions; a relative path starts at the application directory.</summary>
    public required string InstructionsPath { get; init; }
}
