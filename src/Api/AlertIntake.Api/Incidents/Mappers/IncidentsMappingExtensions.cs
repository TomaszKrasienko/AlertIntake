using AlertIntake.Api.Incidents.DTOs;
using AlertIntake.Api.Logs.DTOs;
using AlertIntake.Application.Incidents.DTOs;

namespace AlertIntake.Api.Incidents.Mappers;

public static class IncidentsMappingExtensions
{
    public static IncidentResponseDto ToResponse(this IncidentDto incident) =>
        new(
            incident.Id,
            incident.Fingerprint,
            incident.Status.ToString(),
            incident.Labels,
            incident.Annotations,
            incident.StartsAt,
            incident.GeneratorUrl,
            incident.CreatedAt);

    public static IncidentDetailsResponseDto ToDetailsResponse(this IncidentDto incident) =>
        new(
            incident.Id,
            incident.Fingerprint,
            incident.Status.ToString(),
            incident.Labels,
            incident.Annotations,
            incident.StartsAt,
            incident.GeneratorUrl,
            incident.CreatedAt,
            incident.NeedsHumanReason,
            incident.Evidence?.ToResponse(),
            incident.Diagnosis);

    private static LogEvidenceResponseDto ToResponse(this LogEvidenceDto evidence) =>
        new(
            evidence.Status.ToString(),
            evidence.Reason,
            evidence.Entries.Select(entry => new LogEntryResponseDto(entry.Timestamp, entry.Level, entry.Message)).ToArray(),
            evidence.Truncated,
            evidence.CollectedAt);
}
