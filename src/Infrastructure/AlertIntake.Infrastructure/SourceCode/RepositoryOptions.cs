namespace AlertIntake.Infrastructure.SourceCode;

public sealed record RepositoryOptions
{
    public required string Url { get; init; }

    /// <summary>Branch or tag; without it the default branch is used.</summary>
    public string? Ref { get; init; }

    public string? Subdirectory { get; init; }

    /// <summary>Read-only token. Keep it in user secrets or environment variables, never in appsettings.</summary>
    public string? AccessToken { get; init; }
}
