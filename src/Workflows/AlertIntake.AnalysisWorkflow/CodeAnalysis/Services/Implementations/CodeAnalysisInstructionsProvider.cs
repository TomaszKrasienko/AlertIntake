using AlertIntake.AnalysisWorkflow.CodeAnalysis.Mappers;
using Microsoft.Extensions.Options;

namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;

/// <summary>Reads the instructions file once.</summary>
public sealed class CodeAnalysisInstructionsProvider(IOptions<CodeAnalysisOptions> options) : ICodeAnalysisInstructionsProvider
{
    private readonly Lazy<string> _instructions = new(()
        => File.ReadAllText(options.Value.ToInstructionsFullPath()));

    public string Get()
        => _instructions.Value;
}
