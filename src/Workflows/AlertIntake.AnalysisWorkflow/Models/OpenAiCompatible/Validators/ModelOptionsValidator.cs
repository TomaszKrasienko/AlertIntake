using FluentValidation;

namespace AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.Validators;

public sealed class ModelOptionsValidator : AbstractValidator<ModelOptions>
{
    public ModelOptionsValidator()
    {
        RuleFor(options => options.BaseUrl).Must(IsHttpUrl)
            .WithErrorCode(ModelErrors.BaseUrlInvalidCode).WithMessage("Model:BaseUrl must be an absolute http or https URL.");
        RuleFor(options => options.Name).NotEmpty()
            .WithErrorCode(ModelErrors.NameRequiredCode).WithMessage("Model:Name is not configured.");
    }

    private static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url)
        && (string.Equals(url.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
            || string.Equals(url.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
}
