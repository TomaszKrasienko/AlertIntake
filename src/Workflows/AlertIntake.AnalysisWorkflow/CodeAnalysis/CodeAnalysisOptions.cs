namespace AlertIntake.AnalysisWorkflow.CodeAnalysis;

public sealed record CodeAnalysisOptions
{
    public const string SectionName = "CodeAnalysis";

    /// <summary>File with the model instructions; a relative path starts at the application directory.</summary>
    public required string InstructionsPath { get; init; }

    public int MaxToolCalls { get; init; } = 30;

    public int MaxReadBytes { get; init; } = 256 * 1024;

    public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(5);
}
