using AlertIntake.AnalysisWorkflow.Analysis.Executors;
using Microsoft.Agents.AI.Workflows;

namespace AlertIntake.AnalysisWorkflow.Analysis.Services.Implementations;

public sealed class AnalysisRunner(EvidenceExecutor evidenceExecutor) : IAnalysisRunner
{
    public async Task RunAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        var workflow = new WorkflowBuilder(evidenceExecutor).WithOutputFrom(evidenceExecutor).Build();
        var run = await InProcessExecution
            .RunAsync(workflow, incidentId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        await using (run.ConfigureAwait(false))
        {
            // the workflow reports executor failures as events, not as exceptions
            var failure = run.OutgoingEvents.OfType<WorkflowErrorEvent>().FirstOrDefault();
            if (failure is not null)
            {
                throw new InvalidOperationException("Analysis workflow failed.", failure.Exception);
            }
        }
    }
}
