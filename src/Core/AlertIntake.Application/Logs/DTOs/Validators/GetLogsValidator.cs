using System.Text.RegularExpressions;
using FluentValidation;

namespace AlertIntake.Application.Logs.DTOs.Validators;

/// <summary>Allows only characters that are safe to embed in a log provider's query.</summary>
public sealed partial class GetLogsValidator : AbstractValidator<GetLogsDto>
{
    public GetLogsValidator()
    {
        RuleFor(r => r.Service)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
                .WithErrorCode(LogErrors.ServiceRequiredCode)
                .WithMessage("Service is required.")
            .Matches(SafeValue())
                .WithErrorCode(LogErrors.ServiceInvalidCode)
                .WithMessage("Service may have at most 128 characters: letters, digits, '.', '_' and '-'.");

        RuleFor(r => r.Environment)
            .Matches(SafeValue())
            .WithErrorCode(LogErrors.EnvironmentInvalidCode)
            .WithMessage("Environment may have at most 128 characters: letters, digits, '.', '_' and '-'.");

        RuleFor(r => r.At)
            .NotEmpty()
            .WithErrorCode(LogErrors.MomentRequiredCode)
            .WithMessage("Moment is required.");
    }

    // \z instead of $, because $ also accepts a trailing newline
    [GeneratedRegex(@"^[A-Za-z0-9._-]{1,128}\z", RegexOptions.None, matchTimeoutMilliseconds: 100)]
    private static partial Regex SafeValue();
}
