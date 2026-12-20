using FluentValidation;

namespace AlertIntake.Infrastructure.Logs.Seq.Validators;

public sealed class SeqOptionsValidator : AbstractValidator<SeqOptions>
{
    private const string BaseUrlInvalidMessage = "Seq:BaseUrl must be an absolute http or https URL.";
    private const string ServicePropertyRequiredMessage = "Seq:ServiceProperty is not configured.";
    private const string EnvironmentPropertyRequiredMessage = "Seq:EnvironmentProperty is not configured.";

    public SeqOptionsValidator()
    {
        RuleFor(options => options.BaseUrl).Must(IsHttpUrl)
            .WithErrorCode(SeqErrors.BaseUrlInvalidCode).WithMessage(BaseUrlInvalidMessage);
        RuleFor(options => options.ServiceProperty).NotEmpty()
            .WithErrorCode(SeqErrors.PropertyRequiredCode).WithMessage(ServicePropertyRequiredMessage);
        RuleFor(options => options.EnvironmentProperty).NotEmpty()
            .WithErrorCode(SeqErrors.PropertyRequiredCode).WithMessage(EnvironmentPropertyRequiredMessage);
    }

    private static bool IsHttpUrl(string value)
        => Uri.TryCreate(value, UriKind.Absolute, out var url)
        && (string.Equals(url.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
            || string.Equals(url.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
}
