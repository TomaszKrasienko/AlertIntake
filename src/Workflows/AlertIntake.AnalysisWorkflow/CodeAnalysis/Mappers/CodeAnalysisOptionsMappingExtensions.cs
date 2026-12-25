namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.Mappers;

public static class CodeAnalysisOptionsMappingExtensions
{
    /// <summary>A relative path starts at the application directory.</summary>
    public static string ToInstructionsFullPath(this CodeAnalysisOptions options)
        => Path.Combine(AppContext.BaseDirectory, options.InstructionsPath);
}
