using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents.DTOs;
using OneOf;

namespace AlertIntake.Application.Incidents.Services;

public interface IIncidentQueryService
{
    /// <summary>All stored incidents, newest first.</summary>
    IReadOnlyList<IncidentDto> GetAll();

    OneOf<IncidentDto, ErrorDto> GetById(Guid id);
}
