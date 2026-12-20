namespace AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible;

public sealed record ModelOptions
{
    public const string SectionName = "Model";

    public required string BaseUrl { get; init; }

    public required string Name { get; init; }

    /// <summary>Keep it in user secrets or environment variables, never in appsettings.</summary>
    public string? ApiKey { get; init; }

    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(60);
}
