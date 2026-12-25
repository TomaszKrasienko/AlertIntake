using AlertIntake.Application.Common;
using AlertIntake.Infrastructure.Common;
using AlertIntake.Application.Logs.Services;
using AlertIntake.Application.SourceCode.Services;
using AlertIntake.Infrastructure.Logs;
using AlertIntake.Infrastructure.Logs.Seq;
using AlertIntake.Infrastructure.Logs.Seq.Validators;
using AlertIntake.Infrastructure.Logs.Services.Implementations;
using AlertIntake.Infrastructure.Logs.Validators;
using AlertIntake.Infrastructure.SourceCode;
using AlertIntake.Infrastructure.SourceCode.Services.Implementations;
using AlertIntake.Infrastructure.SourceCode.Validators;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AlertIntake.Infrastructure;

public static class DependencyInjection
{
    private const string SeqApiKeyHeader = "X-Seq-ApiKey";
    private const long MaxResponseBytes = 5 * 1024 * 1024;

    /// <summary>To use another log provider, register a different <see cref="ILogSource"/> here.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.ValidateAndConfigure<LogOptions, LogOptionsValidator>(configuration, LogOptions.SectionName);
        services.AddSingleton<ILogLimitsConfigurationProvider, LogLimitsConfigurationProvider>();
        services.ValidateAndConfigure<SeqOptions, SeqOptionsValidator>(configuration, SeqOptions.SectionName);
        services.AddHttpClient<ILogSource, SeqLogSource>((provider, client) =>
        {
            var seq = provider.GetRequiredService<IOptions<SeqOptions>>().Value;
            client.BaseAddress = new Uri($"{seq.BaseUrl.TrimEnd('/')}/");
            client.Timeout = seq.Timeout;
            client.MaxResponseContentBufferSize = MaxResponseBytes;
            if (!string.IsNullOrWhiteSpace(seq.ApiKey))
            {
                client.DefaultRequestHeaders.Add(SeqApiKeyHeader, seq.ApiKey);
            }
        });
        services.ValidateAndConfigure<SourceCodeOptions, SourceCodeOptionsValidator>(configuration, SourceCodeOptions.SectionName);
        services.AddTransient<ISourceCodeFetcher, GitSourceCodeFetcher>();
        return services;
    }
}
