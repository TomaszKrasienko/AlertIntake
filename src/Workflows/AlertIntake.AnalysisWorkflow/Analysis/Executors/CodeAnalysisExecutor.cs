using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.Logging;

namespace AlertIntake.AnalysisWorkflow.Analysis.Executors;

/// <summary>Third workflow step: analyzes the code when the diagnosis asks for it.</summary>
public sealed class CodeAnalysisExecutor(ICodeAnalysisService codeAnalysisService, ILogger<CodeAnalysisExecutor> logger)
    : Executor<Guid, Guid>(ExecutorId)
{
    private const string ExecutorId = "code-analysis";

    public override async ValueTask<Guid> HandleAsync(
        Guid message,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        var outcome = await codeAnalysisService.AnalyzeAsync(message, cancellationToken).ConfigureAwait(false);
        if (outcome.TryPickT1(out var error, out var incident))
        {
            throw new InvalidOperationException($"Code analysis was not saved: {error.Code}.");
        }

        logger.LogInformation("Code analysis step finished for incident {IncidentId}: status {Status}", message, incident.Status);
        return message;
    }
}
