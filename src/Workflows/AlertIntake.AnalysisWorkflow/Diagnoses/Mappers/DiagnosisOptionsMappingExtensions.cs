namespace AlertIntake.AnalysisWorkflow.Diagnoses.Mappers;

public static class DiagnosisOptionsMappingExtensions
{
    /// <summary>A relative path starts at the application directory.</summary>
    public static string ToInstructionsFullPath(this DiagnosisOptions options)
        => Path.Combine(AppContext.BaseDirectory, options.InstructionsPath);
}
