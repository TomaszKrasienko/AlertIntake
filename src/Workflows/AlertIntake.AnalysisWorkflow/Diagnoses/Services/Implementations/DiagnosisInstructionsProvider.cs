using AlertIntake.AnalysisWorkflow.Diagnoses.Mappers;
using Microsoft.Extensions.Options;

namespace AlertIntake.AnalysisWorkflow.Diagnoses.Services.Implementations;

/// <summary>
/// Reads the model instructions from the configured file, once.
/// </summary>
public sealed class DiagnosisInstructionsProvider(IOptions<DiagnosisOptions> options) : IDiagnosisInstructionsProvider
{
    private readonly Lazy<string> _instructions = new(()
        => File.ReadAllText(options.Value.ToInstructionsFullPath()));

    public string Get()
        => _instructions.Value;
}
