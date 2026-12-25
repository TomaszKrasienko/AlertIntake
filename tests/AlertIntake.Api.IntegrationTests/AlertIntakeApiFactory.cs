using System.Text.Json;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.DTOs;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Enums;
using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.AnalysisWorkflow.Diagnoses.Enums;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services;
using AlertIntake.Application.Common;
using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Services;
using AlertIntake.Application.SourceCode;
using AlertIntake.Application.SourceCode.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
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

    /// <summary>The fake model asks for the source code of this service; the fake code analysis finds the cause.</summary>
    public const string SourceCodeService = "needs-code";

    /// <summary>The fake model asks for the source code of this service; fetching it fails.</summary>
    public const string FetchFailureService = "fetch-failure";
    public const string FetchFailureMessage = "Source code could not be fetched.";

    public const string CodeFile = "Orders.cs";
    public const string CodeDescription = "The order is not checked for null.";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ILogSource>();
            services.AddSingleton<ILogSource, FakeLogSource>();
            services.RemoveAll<ILanguageModel>();
            services.AddSingleton<ILanguageModel, FakeLanguageModel>();
            services.RemoveAll<ISourceCodeFetcher>();
            services.AddSingleton<ISourceCodeFetcher, FakeSourceCodeFetcher>();
            services.RemoveAll<IChatClient>();
            services.AddSingleton<IChatClient, FakeChatClient>();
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

            var needsSourceCode = prompt.Input.Contains($"{ServiceLabel}={SourceCodeService}", StringComparison.Ordinal)
                || prompt.Input.Contains($"{ServiceLabel}={FetchFailureService}", StringComparison.Ordinal);
            var outcome = needsSourceCode ? DiagnosisOutcome.NeedsSourceCode : DiagnosisOutcome.Diagnosed;
            var answer = JsonSerializer.Serialize(new Answer(outcome.ToString(), DiagnosisCause), JsonSerializerOptions.Web);
            return Task.FromResult<OneOf<ModelReplyDto, ErrorDto>>(new ModelReplyDto(answer));
        }

        private sealed record Answer(string Outcome, string Cause);
    }

    private sealed class FakeSourceCodeFetcher : ISourceCodeFetcher
    {
        public async Task<OneOf<SourceCheckout, ErrorDto>> FetchAsync(string service, CancellationToken cancellationToken)
        {
            if (string.Equals(service, FetchFailureService, StringComparison.Ordinal))
            {
                return new ErrorDto(SourceCodeErrors.FetchFailedCode, FetchFailureMessage,
                    new Dictionary<string, string[]>(StringComparer.Ordinal));
            }

            var directory = Directory.CreateTempSubdirectory("alert-intake-checkout-");
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, CodeFile), "public sealed class Orders;", cancellationToken)
                .ConfigureAwait(false);
            return new SourceCheckout(directory.FullName, () =>
            {
                directory.Delete(recursive: true);
                return ValueTask.CompletedTask;
            });
        }
    }

    private sealed class FakeChatClient : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var answer = JsonSerializer.Serialize(
                new CodeAnalysisAnswerDto(nameof(CodeAnalysisOutcome.Found), CodeDescription, [new CodeLocationAnswerDto(CodeFile, 1, 1)]),
                JsonSerializerOptions.Web);
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, answer)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null)
            => null;

        public void Dispose()
        {
        }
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
