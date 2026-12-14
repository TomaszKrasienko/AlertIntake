using AlertIntake.Application.Common;
using AlertIntake.Application.Logs.Services;
using AlertIntake.Infrastructure.Logs.Seq;
using AlertIntake.Infrastructure.Logs.Seq.Validators;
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
        services.AddSingleton<IValidator<SeqOptions>, SeqOptionsValidator>();
        services.AddOptions<SeqOptions>()
            .Bind(configuration.GetSection(SeqOptions.SectionName))
            .ValidateWithFluentValidation();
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
        return services;
    }
}
