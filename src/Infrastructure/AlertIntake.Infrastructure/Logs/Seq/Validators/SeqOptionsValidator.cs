using FluentValidation;

namespace AlertIntake.Infrastructure.Logs.Seq.Validators;

public sealed class SeqOptionsValidator : AbstractValidator<SeqOptions>
{
    public SeqOptionsValidator()
    {
        RuleFor(options => options.BaseUrl).Must(IsHttpUrl)
            .WithErrorCode(SeqErrors.BaseUrlInvalidCode).WithMessage("Seq:BaseUrl must be an absolute http or https URL.");
        RuleFor(options => options.ServiceProperty).NotEmpty()
            .WithErrorCode(SeqErrors.PropertyRequiredCode).WithMessage("Seq:ServiceProperty is not configured.");
        RuleFor(options => options.EnvironmentProperty).NotEmpty()
            .WithErrorCode(SeqErrors.PropertyRequiredCode).WithMessage("Seq:EnvironmentProperty is not configured.");
    }

    private static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url)
        && (string.Equals(url.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
            || string.Equals(url.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
}
