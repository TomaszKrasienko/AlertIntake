using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.Diagnoses.Services;

public interface IDiagnosisService
{
    /// <summary>
    /// Diagnoses an open incident and saves the result on it. A model failure is saved on the incident too;
    /// an error is returned only when nothing could be saved.
    /// </summary>
    Task<OneOf<Incident, ErrorDto>> DiagnoseAsync(Guid incidentId, CancellationToken cancellationToken);
}
