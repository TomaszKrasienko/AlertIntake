using AlertIntake.Application.Common;
using OneOf;

namespace AlertIntake.Application.Incidents.Services;

public interface IEvidenceCollector
{
    /// <summary>
    /// Saves the logs related to an incident, or the reason why there are none, and returns the saved incident.
    /// A log provider failure is not an error: the incident comes back marked as needing a human.
    /// </summary>
    Task<OneOf<Incident, ErrorDto>> CollectAsync(Guid incidentId, CancellationToken cancellationToken);
}
