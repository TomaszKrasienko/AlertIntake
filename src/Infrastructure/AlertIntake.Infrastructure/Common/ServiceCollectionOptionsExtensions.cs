using AlertIntake.Infrastructure.Common.Validators;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace AlertIntake.Infrastructure.Common;

public static class ServiceCollectionOptionsExtensions
{
    /// <summary>
    /// Binds the configuration section to the options, registers their FluentValidation validator
    /// and stops the start when the options do not pass it.
    /// </summary>
    public static IServiceCollection ValidateAndConfigure<TOptions, TValidator>(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName)
        where TOptions : class
        where TValidator : class, IValidator<TOptions>
    {
        services.TryAddSingleton<IValidator<TOptions>, TValidator>();
        services.TryAddSingleton<IValidateOptions<TOptions>, FluentOptionsValidator<TOptions>>();
        services.AddOptions<TOptions>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateOnStart();
        return services;
    }
}
