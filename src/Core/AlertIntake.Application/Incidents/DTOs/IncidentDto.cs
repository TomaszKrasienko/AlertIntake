namespace AlertIntake.Application.Incidents.DTOs;

public sealed record IncidentDto(
    Guid Id,
    string Fingerprint,
    IncidentStatus Status,
    IReadOnlyDictionary<string, string> Labels,
    IReadOnlyDictionary<string, string> Annotations,
    DateTimeOffset StartsAt,
    string? GeneratorUrl,
    DateTimeOffset CreatedAt,
    string? NeedsHumanReason,
    LogEvidenceDto? Evidence,
    string? Diagnosis,
    CodeAnalysisDto? CodeAnalysis);
