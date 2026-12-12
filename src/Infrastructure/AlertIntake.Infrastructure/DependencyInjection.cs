using AlertIntake.Application.Logs.Services;
using AlertIntake.Infrastructure.Logs.Seq;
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
        services.Configure<SeqOptions>(configuration.GetSection(SeqOptions.SectionName));
        services.AddHttpClient<ILogSource, SeqLogSource>((provider, client) =>
        {
            var seq = provider.GetRequiredService<IOptions<SeqOptions>>().Value;
            if (string.IsNullOrWhiteSpace(seq.BaseUrl))
            {
                throw new InvalidOperationException("Seq:BaseUrl is not configured.");
            }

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
