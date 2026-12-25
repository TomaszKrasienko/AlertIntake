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
    public CodeAnalysisResult? CodeAnalysis { get; }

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
        string? diagnosis,
        CodeAnalysisResult? codeAnalysis)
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
        CodeAnalysis = codeAnalysis;
    }

    public Incident WithEvidence(LogEvidence evidence)
        => With(Status, evidence, NeedsHumanReason, Diagnosis, CodeAnalysis);

    public Incident WithDiagnosis(string diagnosis)
        => With(Status, Evidence, NeedsHumanReason, diagnosis, CodeAnalysis);

    public Incident MarkDiagnosed()
        => With(IncidentStatus.Diagnosed, Evidence, NeedsHumanReason, Diagnosis, CodeAnalysis);

    public Incident MarkNeedsSourceCode()
        => With(IncidentStatus.NeedsSourceCode, Evidence, NeedsHumanReason, Diagnosis, CodeAnalysis);

    public Incident MarkNeedsFix(CodeAnalysisResult codeAnalysis)
        => With(IncidentStatus.NeedsFix, Evidence, NeedsHumanReason, Diagnosis, codeAnalysis);

    public Incident MarkNeedsHuman(string reason)
        => With(IncidentStatus.NeedsHuman, Evidence, reason, Diagnosis, CodeAnalysis);

    private Incident With(
        IncidentStatus status,
        LogEvidence? evidence,
        string? needsHumanReason,
        string? diagnosis,
        CodeAnalysisResult? codeAnalysis)
        => new(Id, Fingerprint, status, Labels, Annotations, StartsAt, GeneratorUrl, CreatedAt, evidence,
            needsHumanReason, diagnosis, codeAnalysis);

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
            diagnosis: null,
            codeAnalysis: null);
    }
}
