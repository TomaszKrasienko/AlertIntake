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
    public LogEvidence? Evidence { get; }
    public string? NeedsHumanReason { get; }

    private Incident(
        Guid id,
        string fingerprint,
        IncidentStatus status,
        IReadOnlyDictionary<string, string> labels,
        IReadOnlyDictionary<string, string> annotations,
        DateTimeOffset startsAt,
        string? generatorUrl,
        DateTimeOffset createdAt,
        LogEvidence? evidence,
        string? needsHumanReason)
    {
        Id = id;
        Fingerprint = fingerprint;
        Status = status;
        Labels = labels;
        Annotations = annotations;
        StartsAt = startsAt;
        GeneratorUrl = generatorUrl;
        CreatedAt = createdAt;
        Evidence = evidence;
        NeedsHumanReason = needsHumanReason;
    }

    public Incident WithEvidence(LogEvidence evidence) =>
        new(Id, Fingerprint, Status, Labels, Annotations, StartsAt, GeneratorUrl, CreatedAt, evidence, NeedsHumanReason);

    public Incident MarkNeedsHuman(string reason)
    {
        return new Incident(Id, Fingerprint, IncidentStatus.NeedsHuman, Labels, Annotations, StartsAt, GeneratorUrl,
            CreatedAt, Evidence, reason);
    }

    public static Incident Create(
        string fingerprint,
        IReadOnlyDictionary<string, string> labels,
        IReadOnlyDictionary<string, string> annotations,
        DateTimeOffset startsAt,
        string? generatorUrl,
        DateTimeOffset createdAt)
    {
        return new Incident(
            Guid.NewGuid(),
            fingerprint,
            IncidentStatus.Open,
            labels,
            annotations,
            startsAt,
            generatorUrl,
            createdAt,
            evidence: null,
            needsHumanReason: null);
    }
}
