namespace AlertIntake.Api.IntegrationTests;

/// <summary>Builds Alertmanager webhook (v4) request bodies.</summary>
internal static class Payloads
{
    public static object Firing(params string[] fingerprints) => Webhook("firing", fingerprints);

    public static object FiringFor(string service, string fingerprint) => Webhook("firing", [fingerprint], service);

    public static object Resolved(params string[] fingerprints) => Webhook("resolved", fingerprints);

    private static object Webhook(string status, string[] fingerprints, string service = "orders") => new
    {
        version = "4",
        groupKey = "{}:{alertname=\"High5xx\"}",
        status,
        receiver = "alert-intake",
        alerts = fingerprints.Select(fingerprint => new
        {
            status,
            fingerprint,
            labels = new Dictionary<string, string>(StringComparer.Ordinal) { ["alertname"] = "High5xx", ["service"] = service },
            annotations = new Dictionary<string, string>(StringComparer.Ordinal) { ["summary"] = "5xx rate above threshold" },
            startsAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
            generatorURL = "http://prometheus/graph",
        }).ToArray(),
    };
}
