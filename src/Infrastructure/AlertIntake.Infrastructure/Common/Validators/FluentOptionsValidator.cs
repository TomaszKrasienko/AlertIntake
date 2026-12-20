using FluentValidation;
using Microsoft.Extensions.Options;

namespace AlertIntake.Infrastructure.Common.Validators;

/// <summary>Checks options with their FluentValidation validator.</summary>
public sealed class FluentOptionsValidator<TOptions>(IValidator<TOptions> validator) : IValidateOptions<TOptions>
    where TOptions : class
{
    public ValidateOptionsResult Validate(string? name, TOptions options)
    {
        var validation = validator.Validate(options);
        if (!validation.IsValid)
        {
            return ValidateOptionsResult.Fail(validation.Errors.Select(failure => failure.ErrorMessage));
        }

        return ValidateOptionsResult.Success;
    }
}
