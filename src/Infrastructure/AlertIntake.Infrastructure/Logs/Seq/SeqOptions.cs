namespace AlertIntake.Infrastructure.Logs.Seq;

public sealed record SeqOptions
{
    public const string SectionName = "Seq";

    public required string BaseUrl { get; init; }

    /// <summary>Optional. Keep it in user secrets or environment variables, never in appsettings.</summary>
    public string? ApiKey { get; init; }

    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>Seq expression that holds the service name, e.g. "service" or "@Resource.service.name".</summary>
    public string ServiceProperty { get; init; } = "service";

    public string EnvironmentProperty { get; init; } = "environment";
}
