using AlertIntake.AnalysisWorkflow.Diagnoses.Mappers;
using FluentValidation;

namespace AlertIntake.AnalysisWorkflow.Diagnoses.Validators;

public sealed class DiagnosisOptionsValidator : AbstractValidator<DiagnosisOptions>
{
    public DiagnosisOptionsValidator()
    {
        RuleFor(options => options.InstructionsPath)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(DiagnosisErrors.InstructionsPathRequiredCode)
            .WithMessage("Diagnosis:InstructionsPath is not configured.")
            .Must((options, _) => File.Exists(options.ToInstructionsFullPath()))
            .WithErrorCode(DiagnosisErrors.InstructionsFileMissingCode)
            .WithMessage("Diagnosis:InstructionsPath does not point to a file.");
    }
}
