using AlertIntake.Application.Alerts.DTOs;
using FluentValidation;

namespace AlertIntake.Application.Alerts.DTOs.Validators;

public sealed class IncomingAlertValidator : AbstractValidator<IncomingAlertDto>
{
    public const int MaxFingerprintLength = 64;
    public const int MaxLabels = 64;
    public const int MaxValueLength = 4096;

    public IncomingAlertValidator()
    {
        RuleFor(a => a.Fingerprint)
            .NotEmpty()
                .WithErrorCode(AlertErrors.FingerprintRequiredCode)
                .WithMessage("Fingerprint is required.")
            .MaximumLength(MaxFingerprintLength)
                .WithErrorCode(AlertErrors.FingerprintTooLongCode)
                .WithMessage($"Fingerprint may have at most {MaxFingerprintLength} characters.");

        RuleFor(a => a.Status)
            .IsInEnum()
            .WithErrorCode(AlertErrors.StatusInvalidCode)
            .WithMessage("Status must be 'firing' or 'resolved'.");

        RuleFor(a => a.Labels)
            .Must(BeWithinLimits)
            .WithErrorCode(AlertErrors.LabelsOutOfLimitsCode)
            .WithMessage("Too many labels or a value is too long.");

        RuleFor(a => a.Annotations)
            .Must(BeWithinLimits)
            .WithErrorCode(AlertErrors.AnnotationsOutOfLimitsCode)
            .WithMessage("Too many annotations or a value is too long.");
    }

    private static bool BeWithinLimits(IReadOnlyDictionary<string, string> values) =>
        values.Count <= MaxLabels && values.Values.All(v => v.Length <= MaxValueLength);
}
