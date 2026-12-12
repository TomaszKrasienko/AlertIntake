using AlertIntake.Application.Common;
using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OneOf;

namespace AlertIntake.Api.IntegrationTests;

/// <summary>The API with a fake log provider, so that the background analysis never calls Seq.</summary>
public sealed class AlertIntakeApiFactory : WebApplicationFactory<Program>
{
    public const string LogMessage = "Database timeout";

    /// <summary>The fake log provider fails for this service.</summary>
    public const string UnavailableService = "unavailable";
    public const string UnavailableMessage = "Log provider is unavailable.";

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ILogSource>();
            services.AddSingleton<ILogSource, FakeLogSource>();
        });

    private sealed class FakeLogSource : ILogSource
    {
        public Task<OneOf<LogBatchDto, ErrorDto>> QueryAsync(LogQueryDto query, CancellationToken cancellationToken)
        {
            if (string.Equals(query.Service, UnavailableService, StringComparison.Ordinal))
            {
                var error = new ErrorDto(LogErrors.SourceUnavailableCode, UnavailableMessage,
                    new Dictionary<string, string[]>(StringComparer.Ordinal));
                return Task.FromResult<OneOf<LogBatchDto, ErrorDto>>(error);
            }

            var batch = new LogBatchDto([new LogEntryDto(query.From, "Error", LogMessage)]);
            return Task.FromResult<OneOf<LogBatchDto, ErrorDto>>(batch);
        }
    }
}
