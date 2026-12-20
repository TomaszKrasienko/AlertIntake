using AlertIntake.Application.Incidents.Services;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.Logging;

namespace AlertIntake.AnalysisWorkflow.Analysis.Executors;

/// <summary>First workflow step: saves the logs related to the incident as evidence.</summary>
public sealed class EvidenceExecutor(IEvidenceCollector evidenceCollector, ILogger<EvidenceExecutor> logger)
    : Executor<Guid, Guid>(ExecutorId)
{
    private const string ExecutorId = "evidence";

    public override async ValueTask<Guid> HandleAsync(
        Guid message,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Analysis started for incident {IncidentId}", message);

        var outcome = await evidenceCollector.CollectAsync(message, cancellationToken).ConfigureAwait(false);
        if (outcome.TryPickT1(out var error, out var incident))
        {
            throw new InvalidOperationException($"Evidence was not saved: {error.Code}.");
        }

        // status only, never log content
        logger.LogInformation(
            "Evidence step finished for incident {IncidentId}: status {Status}, evidence {EvidenceStatus}",
            message, incident.Status, incident.Evidence?.Status);
        return message;
    }
}
