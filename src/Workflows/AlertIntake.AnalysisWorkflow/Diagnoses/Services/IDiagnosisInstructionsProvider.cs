namespace AlertIntake.AnalysisWorkflow.Diagnoses.Services;

public interface IDiagnosisInstructionsProvider
{
    /// <summary>Our trusted instructions for the model.</summary>
    string Get();
}
