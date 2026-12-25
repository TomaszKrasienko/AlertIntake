namespace AlertIntake.Api.Incidents.DTOs;

/// <param name="NeedsHumanReason">Set when the status is NeedsHuman.</param>
/// <param name="Evidence">Null when nothing has been collected.</param>
/// <param name="Diagnosis">Probable cause stated by the model: untrusted text. Null when there is none.</param>
/// <param name="CodeAnalysis">Cause found in the code, stated by the model: untrusted text. Null when there is none.</param>
public sealed record IncidentDetailsResponseDto(
    Guid Id,
    string Fingerprint,
    string Status,
    IReadOnlyDictionary<string, string> Labels,
    IReadOnlyDictionary<string, string> Annotations,
    DateTimeOffset StartsAt,
    string? GeneratorUrl,
    DateTimeOffset CreatedAt,
    string? NeedsHumanReason,
    LogEvidenceResponseDto? Evidence,
    string? Diagnosis,
    CodeAnalysisResponseDto? CodeAnalysis);
