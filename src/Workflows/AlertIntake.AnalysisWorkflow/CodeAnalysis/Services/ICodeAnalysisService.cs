using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.Services;

public interface ICodeAnalysisService
{
    Task<OneOf<Incident, ErrorDto>> AnalyzeAsync(Guid incidentId, CancellationToken cancellationToken);
}
