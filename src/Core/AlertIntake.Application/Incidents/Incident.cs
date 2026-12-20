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
    public string? Diagnosis { get; }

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
        string? needsHumanReason,
        string? diagnosis)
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
        Diagnosis = diagnosis;
    }

    public Incident WithEvidence(LogEvidence evidence)
        => With(Status, evidence, NeedsHumanReason, Diagnosis);

    public Incident WithDiagnosis(string diagnosis)
        => With(Status, Evidence, NeedsHumanReason, diagnosis);

    public Incident MarkDiagnosed()
        => With(IncidentStatus.Diagnosed, Evidence, NeedsHumanReason, Diagnosis);

    public Incident MarkNeedsSourceCode()
        => With(IncidentStatus.NeedsSourceCode, Evidence, NeedsHumanReason, Diagnosis);

    public Incident MarkNeedsHuman(string reason)
        => With(IncidentStatus.NeedsHuman, Evidence, reason, Diagnosis);

    private Incident With(IncidentStatus status, LogEvidence? evidence, string? needsHumanReason, string? diagnosis)
        => new(Id, Fingerprint, status, Labels, Annotations, StartsAt, GeneratorUrl, CreatedAt, evidence,
            needsHumanReason, diagnosis);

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
            needsHumanReason: null,
            diagnosis: null);
    }
}
