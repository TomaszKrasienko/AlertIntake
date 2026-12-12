namespace AlertIntake.Infrastructure.Logs.Seq;

public sealed class SeqOptions
{
    public const string SectionName = "Seq";

    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Optional. Keep it in user secrets or environment variables, never in appsettings.</summary>
    public string? ApiKey { get; set; }

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>Seq expression that holds the service name, e.g. "service" or "@Resource.service.name".</summary>
    public string ServiceProperty { get; set; } = "service";

    public string EnvironmentProperty { get; set; } = "environment";
}
