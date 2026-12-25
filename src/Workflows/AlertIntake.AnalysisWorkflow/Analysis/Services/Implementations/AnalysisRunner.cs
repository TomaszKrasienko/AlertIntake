using AlertIntake.AnalysisWorkflow.Analysis.Executors;
using Microsoft.Agents.AI.Workflows;

namespace AlertIntake.AnalysisWorkflow.Analysis.Services.Implementations;

public sealed class AnalysisRunner(
    EvidenceExecutor evidenceExecutor,
    DiagnosisExecutor diagnosisExecutor,
    CodeAnalysisExecutor codeAnalysisExecutor) : IAnalysisRunner
{
    public const string FailureMessage = "Analysis workflow failed.";

    public async Task RunAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        var workflow = new WorkflowBuilder(evidenceExecutor)
            .AddEdge(evidenceExecutor, diagnosisExecutor)
            .AddEdge(diagnosisExecutor, codeAnalysisExecutor)
            .WithOutputFrom(codeAnalysisExecutor)
            .Build();
        var run = await InProcessExecution
            .RunAsync(workflow, incidentId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        await using (run.ConfigureAwait(false))
        {
            // the workflow reports executor failures as events, not as exceptions
            var failure = run.OutgoingEvents.OfType<WorkflowErrorEvent>().FirstOrDefault();
            if (failure is not null)
            {
                throw new InvalidOperationException(FailureMessage, failure.Exception);
            }
        }
    }
}
