using AlertIntake.AnalysisWorkflow.Diagnoses.Mappers;
using FluentValidation;

namespace AlertIntake.AnalysisWorkflow.Diagnoses.Validators;

public sealed class DiagnosisOptionsValidator : AbstractValidator<DiagnosisOptions>
{
    private const string InstructionsPathRequiredMessage = "Diagnosis:InstructionsPath is not configured.";
    private const string InstructionsFileMissingMessage = "Diagnosis:InstructionsPath does not point to a file.";

    public DiagnosisOptionsValidator()
    {
        RuleFor(options => options.InstructionsPath)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(DiagnosisErrors.InstructionsPathRequiredCode)
            .WithMessage(InstructionsPathRequiredMessage)
            .Must((options, _) => File.Exists(options.ToInstructionsFullPath()))
            .WithErrorCode(DiagnosisErrors.InstructionsFileMissingCode)
            .WithMessage(InstructionsFileMissingMessage);
    }
}
