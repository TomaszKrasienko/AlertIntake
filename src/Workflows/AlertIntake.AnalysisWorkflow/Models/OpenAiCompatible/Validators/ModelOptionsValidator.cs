using FluentValidation;

namespace AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.Validators;

public sealed class ModelOptionsValidator : AbstractValidator<ModelOptions>
{
    private const string BaseUrlInvalidMessage = "Model:BaseUrl must be an absolute http or https URL.";
    private const string NameRequiredMessage = "Model:Name is not configured.";

    public ModelOptionsValidator()
    {
        RuleFor(options => options.BaseUrl).Must(IsHttpUrl)
            .WithErrorCode(ModelErrors.BaseUrlInvalidCode).WithMessage(BaseUrlInvalidMessage);
        RuleFor(options => options.Name).NotEmpty()
            .WithErrorCode(ModelErrors.NameRequiredCode).WithMessage(NameRequiredMessage);
    }

    private static bool IsHttpUrl(string value)
        => Uri.TryCreate(value, UriKind.Absolute, out var url)
        && (string.Equals(url.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
            || string.Equals(url.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
}
