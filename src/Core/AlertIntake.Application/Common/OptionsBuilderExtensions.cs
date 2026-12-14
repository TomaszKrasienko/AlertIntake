using AlertIntake.Application.Common.Validators;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AlertIntake.Application.Common;

public static class OptionsBuilderExtensions
{
    /// <summary>Stops the start when the options do not pass their registered FluentValidation validator.</summary>
    public static OptionsBuilder<TOptions> ValidateWithFluentValidation<TOptions>(this OptionsBuilder<TOptions> builder)
        where TOptions : class
    {
        builder.Services.AddSingleton<IValidateOptions<TOptions>, FluentOptionsValidator<TOptions>>();
        return builder.ValidateOnStart();
    }
}
