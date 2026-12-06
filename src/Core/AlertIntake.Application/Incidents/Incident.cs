namespace AlertIntake.Application.Incidents;

public sealed class Incident
{
    public Guid Id { get; }
    public string Fingerprint { get; }
    public IncidentStatus Status { get; }
    public IReadOnlyDictionary<string, string> Labels { get; }
    public IReadOnlyDictionary<string, string> Annotations { get; }
    public DateTimeOffset StartsAt { get; }
    public string? GeneratorUrl { get; }
    public DateTimeOffset CreatedAt { get; }

    private Incident(
        Guid id,
        string fingerprint,
        IncidentStatus status,
        IReadOnlyDictionary<string, string> labels,
        IReadOnlyDictionary<string, string> annotations,
        DateTimeOffset startsAt,
        string? generatorUrl,
        DateTimeOffset createdAt)
    {
        Id = id;
        Fingerprint = fingerprint;
        Status = status;
        Labels = labels;
        Annotations = annotations;
        StartsAt = startsAt;
        GeneratorUrl = generatorUrl;
        CreatedAt = createdAt;
    }

    public static Incident Create(
        string fingerprint,
        IReadOnlyDictionary<string, string> labels,
        IReadOnlyDictionary<string, string> annotations,
        DateTimeOffset startsAt,
        string? generatorUrl,
        DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fingerprint);
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(annotations);

        return new Incident(
            Guid.NewGuid(),
            fingerprint,
            IncidentStatus.Open,
            labels,
            annotations,
            startsAt,
            generatorUrl,
            createdAt);
    }
}
