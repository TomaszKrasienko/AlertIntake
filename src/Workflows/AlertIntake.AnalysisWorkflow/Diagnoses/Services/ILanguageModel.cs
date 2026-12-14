using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.Application.Common;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.Diagnoses.Services;

/// <summary>Text-in, text-out model provider without tools. Failures are returned with <see cref="DiagnosisErrors.ModelUnavailableCode"/>.</summary>
public interface ILanguageModel
{
    Task<OneOf<ModelReplyDto, ErrorDto>> CompleteAsync(ModelPromptDto prompt, CancellationToken cancellationToken);
}
