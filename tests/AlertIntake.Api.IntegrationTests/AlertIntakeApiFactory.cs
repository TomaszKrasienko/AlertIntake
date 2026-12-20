using System.Text.Json;
using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.AnalysisWorkflow.Diagnoses.Enums;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services;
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

/// <summary>The API with fake log and model providers, so that the background analysis calls neither Seq nor a model.</summary>
public sealed class AlertIntakeApiFactory : WebApplicationFactory<Program>
{
    public const string LogMessage = "Database timeout";
    private const string LogLevel = "Error";
    private const string ServiceLabel = "service";

    /// <summary>The fake log provider fails for this service.</summary>
    public const string UnavailableService = "unavailable";
    public const string UnavailableMessage = "Log provider is unavailable.";

    public const string DiagnosisCause = "The database did not answer in time.";

    /// <summary>The fake model provider fails for this service.</summary>
    public const string ModelFailureService = "model-failure";
    public const string ModelFailureMessage = "Model provider is unavailable.";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ILogSource>();
            services.AddSingleton<ILogSource, FakeLogSource>();
            services.RemoveAll<ILanguageModel>();
            services.AddSingleton<ILanguageModel, FakeLanguageModel>();
        });

    private sealed class FakeLanguageModel : ILanguageModel
    {
        public Task<OneOf<ModelReplyDto, ErrorDto>> CompleteAsync(ModelPromptDto prompt, CancellationToken cancellationToken)
        {
            if (prompt.Input.Contains($"{ServiceLabel}={ModelFailureService}", StringComparison.Ordinal))
            {
                var error = new ErrorDto(DiagnosisErrors.ModelUnavailableCode, ModelFailureMessage,
                    new Dictionary<string, string[]>(StringComparer.Ordinal));
                return Task.FromResult<OneOf<ModelReplyDto, ErrorDto>>(error);
            }

            var answer = JsonSerializer.Serialize(new Answer(nameof(DiagnosisOutcome.Diagnosed), DiagnosisCause), JsonSerializerOptions.Web);
            return Task.FromResult<OneOf<ModelReplyDto, ErrorDto>>(new ModelReplyDto(answer));
        }

        private sealed record Answer(string Outcome, string Cause);
    }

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

            var batch = new LogBatchDto([new LogEntryDto(query.From, LogLevel, LogMessage)]);
            return Task.FromResult<OneOf<LogBatchDto, ErrorDto>>(batch);
        }
    }
}
