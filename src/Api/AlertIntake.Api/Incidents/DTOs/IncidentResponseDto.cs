namespace AlertIntake.Api.Incidents.DTOs;

public sealed record IncidentResponseDto(
    Guid Id,
    string Fingerprint,
    string Status,
    IReadOnlyDictionary<string, string> Labels,
    IReadOnlyDictionary<string, string> Annotations,
    DateTimeOffset StartsAt,
    string? GeneratorUrl,
    DateTimeOffset CreatedAt);
