namespace AlertIntake.Infrastructure.SourceCode;

public sealed record SourceCodeOptions
{
    public const string SectionName = "SourceCode";

    /// <summary>Directory for the temporary copies of repositories.</summary>
    public required string WorkingDirectory { get; init; }

    public TimeSpan CloneTimeout { get; init; } = TimeSpan.FromMinutes(2);

    /// <summary>Repository of each service, keyed by the value of the alert label <c>service</c>.</summary>
    public IReadOnlyDictionary<string, RepositoryOptions> Repositories { get; init; } =
        new Dictionary<string, RepositoryOptions>(StringComparer.Ordinal);
}
