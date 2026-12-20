using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents.DTOs;
using AlertIntake.Application.Incidents.Mappers;
using OneOf;

namespace AlertIntake.Application.Incidents.Services.Implementations;

public sealed class IncidentQueryService(IIncidentRepository repository) : IIncidentQueryService
{
    public IReadOnlyList<IncidentDto> GetAll() =>
        repository.GetAll()
            .OrderByDescending(incident => incident.CreatedAt)
            .ThenBy(incident => incident.Fingerprint, StringComparer.Ordinal)
            .Select(incident => incident.ToDto())
            .ToArray();

    public OneOf<IncidentDto, ErrorDto> GetById(Guid id)
    {
        var incident = repository.GetById(id);
        if (incident is null)
        {
            return new ErrorDto(IncidentErrors.NotFoundCode, IncidentErrors.NotFoundMessage,
                new Dictionary<string, string[]>(StringComparer.Ordinal));
        }

        return incident.ToDto();
    }
}
