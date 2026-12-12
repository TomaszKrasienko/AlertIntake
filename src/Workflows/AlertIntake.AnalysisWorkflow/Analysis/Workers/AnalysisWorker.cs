using AlertIntake.AnalysisWorkflow.Analysis.Services.Implementations;
using AlertIntake.Application.Incidents.Services;
using Microsoft.Extensions.Hosting;

namespace AlertIntake.AnalysisWorkflow.Analysis.Workers;

/// <summary>Analyzes new incidents one by one, in the background.</summary>
public sealed class AnalysisWorker(IIncidentQueue queue, IncidentProcessor processor) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var incidentId in queue.DequeueAllAsync(stoppingToken).ConfigureAwait(false))
        {
            await processor.ProcessAsync(incidentId, stoppingToken).ConfigureAwait(false);
        }
    }
}
