using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.Application.Common;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.Services;

/// <summary>A model that reads code with read-only tools and answers with text.</summary>
public interface ICodeAnalysisAgent
{
    Task<OneOf<ModelReplyDto, ErrorDto>> RunAsync(
        ModelPromptDto prompt,
        RepositoryReader reader,
        CancellationToken cancellationToken);
}
