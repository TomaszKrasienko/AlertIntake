using AlertIntake.Api.Incidents.DTOs;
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
}
