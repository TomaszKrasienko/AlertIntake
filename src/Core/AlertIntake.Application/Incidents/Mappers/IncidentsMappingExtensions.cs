using AlertIntake.Application.Incidents.DTOs;

namespace AlertIntake.Application.Incidents.Mappers;

public static class IncidentsMappingExtensions
{
    public static IncidentDto ToDto(this Incident incident) =>
        new(
            incident.Id,
            incident.Fingerprint,
            incident.Status,
            incident.Labels,
            incident.Annotations,
            incident.StartsAt,
            incident.GeneratorUrl,
            incident.CreatedAt);
}
