using AlertIntake.Application.Incidents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AlertIntake.AnalysisWorkflow.Analysis.Services.Implementations;

/// <summary>Runs the analysis of one incident and keeps a failure from stopping the worker.</summary>
public sealed class IncidentProcessor(
    IServiceScopeFactory scopes,
    IIncidentRepository repository,
    ILogger<IncidentProcessor> logger)
{
    public async Task ProcessAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        try
        {
            var scope = scopes.CreateAsyncScope();
            await using (scope.ConfigureAwait(false))
            {
                // resolved inside the try: a configuration error must not stop the worker
                var runner = scope.ServiceProvider.GetRequiredService<IAnalysisRunner>();
                await runner.RunAsync(incidentId, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Analysis failed for incident {IncidentId}", incidentId);
            MarkNeedsHuman(incidentId);
        }
    }

    // the reason is generic on purpose: exception messages may carry secrets
    private void MarkNeedsHuman(Guid incidentId)
    {
        var incident = repository.GetById(incidentId);
        if (incident is not null && !repository.TryReplace(incident, incident.MarkNeedsHuman(AnalysisRunner.FailureMessage)))
        {
            logger.LogWarning("Incident {IncidentId} changed, it was not marked as needing a human", incidentId);
        }
    }
}
