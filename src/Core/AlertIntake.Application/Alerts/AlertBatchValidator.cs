using FluentValidation;

namespace AlertIntake.Application.Alerts;

public sealed class AlertBatchValidator : AbstractValidator<AlertBatch>
{
    public const int MaxAlerts = 500;

    public AlertBatchValidator()
    {
        RuleFor(b => b.Alerts)
            .NotEmpty()
                .WithErrorCode(AlertErrors.BatchEmptyCode)
                .WithMessage("A batch must contain at least one alert.")
            .Must(a => a.Count <= MaxAlerts)
                .WithErrorCode(AlertErrors.BatchTooLargeCode)
                .WithMessage($"A batch may contain at most {MaxAlerts} alerts.");

        RuleForEach(b => b.Alerts).SetValidator(new IncomingAlertValidator());
    }
}
