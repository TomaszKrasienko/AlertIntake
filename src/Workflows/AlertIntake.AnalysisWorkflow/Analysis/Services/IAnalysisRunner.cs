namespace AlertIntake.AnalysisWorkflow.Analysis.Services;

/// <summary>Runs the analysis workflow for one incident; throws when the run fails.</summary>
public interface IAnalysisRunner
{
    Task RunAsync(Guid incidentId, CancellationToken cancellationToken);
}
