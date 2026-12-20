using AlertIntake.Application.Logs;
using FluentValidation;

namespace AlertIntake.Infrastructure.Logs.Validators;

public sealed class LogOptionsValidator : AbstractValidator<LogOptions>
{
    private const string WindowBeforeNegativeMessage = "Logs:WindowBefore must not be negative.";
    private const string WindowAfterNegativeMessage = "Logs:WindowAfter must not be negative.";

    public LogOptionsValidator()
    {
        RuleFor(options => options.WindowBefore).GreaterThanOrEqualTo(TimeSpan.Zero)
            .WithErrorCode(LogErrors.WindowNegativeCode).WithMessage(WindowBeforeNegativeMessage);
        RuleFor(options => options.WindowAfter).GreaterThanOrEqualTo(TimeSpan.Zero)
            .WithErrorCode(LogErrors.WindowNegativeCode).WithMessage(WindowAfterNegativeMessage);
    }
}
