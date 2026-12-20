using AlertIntake.AnalysisWorkflow.Diagnoses.Services;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.Logging;

namespace AlertIntake.AnalysisWorkflow.Analysis.Executors;

/// <summary>Second workflow step: saves the diagnosis of the incident.</summary>
public sealed class DiagnosisExecutor(IDiagnosisService diagnosisService, ILogger<DiagnosisExecutor> logger)
    : Executor<Guid, Guid>(ExecutorId)
{
    private const string ExecutorId = "diagnosis";

    public override async ValueTask<Guid> HandleAsync(
        Guid message,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        var outcome = await diagnosisService.DiagnoseAsync(message, cancellationToken).ConfigureAwait(false);
        if (outcome.TryPickT1(out var error, out var incident))
        {
            throw new InvalidOperationException($"Diagnosis was not saved: {error.Code}.");
        }

        logger.LogInformation("Diagnosis step finished for incident {IncidentId}: status {Status}", message, incident.Status);
        return message;
    }
}
