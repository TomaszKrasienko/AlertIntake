using FluentValidation;

namespace AlertIntake.Application.Logs.Validators;

public sealed class LogOptionsValidator : AbstractValidator<LogOptions>
{
    public LogOptionsValidator()
    {
        RuleFor(options => options.WindowBefore).GreaterThanOrEqualTo(TimeSpan.Zero)
            .WithErrorCode(LogErrors.WindowNegativeCode).WithMessage("Logs:WindowBefore must not be negative.");
        RuleFor(options => options.WindowAfter).GreaterThanOrEqualTo(TimeSpan.Zero)
            .WithErrorCode(LogErrors.WindowNegativeCode).WithMessage("Logs:WindowAfter must not be negative.");
    }
}
