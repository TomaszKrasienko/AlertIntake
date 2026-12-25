using AlertIntake.AnalysisWorkflow.CodeAnalysis.Mappers;
using FluentValidation;

namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.Validators;

public sealed class CodeAnalysisOptionsValidator : AbstractValidator<CodeAnalysisOptions>
{
    private const string InstructionsPathRequiredMessage = "CodeAnalysis:InstructionsPath is not configured.";
    private const string InstructionsFileMissingMessage = "CodeAnalysis:InstructionsPath does not point to a file.";
    private const string MaxToolCallsNotPositiveMessage = "CodeAnalysis:MaxToolCalls must be greater than zero.";
    private const string MaxReadBytesNotPositiveMessage = "CodeAnalysis:MaxReadBytes must be greater than zero.";
    private const string TimeoutNotPositiveMessage = "CodeAnalysis:Timeout must be greater than zero.";

    public CodeAnalysisOptionsValidator()
    {
        RuleFor(options => options.InstructionsPath)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(CodeAnalysisErrors.InstructionsPathRequiredCode)
            .WithMessage(InstructionsPathRequiredMessage)
            .Must((options, _) => File.Exists(options.ToInstructionsFullPath()))
            .WithErrorCode(CodeAnalysisErrors.InstructionsFileMissingCode)
            .WithMessage(InstructionsFileMissingMessage);
        RuleFor(options => options.MaxToolCalls).GreaterThan(0)
            .WithErrorCode(CodeAnalysisErrors.LimitNotPositiveCode).WithMessage(MaxToolCallsNotPositiveMessage);
        RuleFor(options => options.MaxReadBytes).GreaterThan(0)
            .WithErrorCode(CodeAnalysisErrors.LimitNotPositiveCode).WithMessage(MaxReadBytesNotPositiveMessage);
        RuleFor(options => options.Timeout).GreaterThan(TimeSpan.Zero)
            .WithErrorCode(CodeAnalysisErrors.LimitNotPositiveCode).WithMessage(TimeoutNotPositiveMessage);
    }
}
