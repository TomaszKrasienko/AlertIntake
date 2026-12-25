using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net.Http.Headers;
using AlertIntake.AnalysisWorkflow.Analysis.Executors;
using AlertIntake.AnalysisWorkflow.Analysis.Services;
using AlertIntake.AnalysisWorkflow.Analysis.Services.Implementations;
using AlertIntake.AnalysisWorkflow.Analysis.Workers;
using AlertIntake.AnalysisWorkflow.CodeAnalysis;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Validators;
using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services.Implementations;
using AlertIntake.AnalysisWorkflow.Diagnoses.Validators;
using AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible;
using AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.Validators;
using AlertIntake.Application.Common;
using AlertIntake.Infrastructure.Common;
using FluentValidation;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenAI;

namespace AlertIntake.AnalysisWorkflow;

public static class DependencyInjection
{
    private const long MaxModelResponseBytes = 1024 * 1024;
    private const string BearerScheme = "Bearer";
    private const string MissingApiKeyPlaceholder = "not-configured";

    public static IServiceCollection AddAnalysisWorkflow(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddLanguageModel(configuration);
        services.ValidateAndConfigure<DiagnosisOptions, DiagnosisOptionsValidator>(configuration, DiagnosisOptions.SectionName);
        services.AddSingleton<IDiagnosisInstructionsProvider, DiagnosisInstructionsProvider>();
        services.AddSingleton<DiagnosisPromptFactory>();
        services.AddTransient<IDiagnosisService, DiagnosisService>();
        services.AddCodeAnalysis(configuration);
        services.AddSingleton<IncidentProcessor>();
        services.AddTransient<EvidenceExecutor>();
        services.AddTransient<DiagnosisExecutor>();
        services.AddTransient<CodeAnalysisExecutor>();
        services.AddTransient<IAnalysisRunner, AnalysisRunner>();
        services.AddHostedService<AnalysisWorker>();
        return services;
    }

    private static void AddCodeAnalysis(this IServiceCollection services, IConfiguration configuration)
    {
        services.ValidateAndConfigure<CodeAnalysisOptions, CodeAnalysisOptionsValidator>(configuration, CodeAnalysisOptions.SectionName);
        services.AddSingleton<ICodeAnalysisInstructionsProvider, CodeAnalysisInstructionsProvider>();
        services.AddSingleton<CodeAnalysisPromptFactory>();
        services.AddSingleton<RepositoryTools>();
        services.AddSingleton(CreateChatClient);
        services.AddTransient<ICodeAnalysisAgent, CodeAnalysisAgent>();
        services.AddTransient<ICodeAnalysisService, CodeAnalysisService>();
    }

    private static IChatClient CreateChatClient(IServiceProvider provider)
    {
        var model = provider.GetRequiredService<IOptions<ModelOptions>>().Value;
        var credential = new ApiKeyCredential(string.IsNullOrWhiteSpace(model.ApiKey) ? MissingApiKeyPlaceholder : model.ApiKey);
        var clientOptions = new OpenAIClientOptions
        {
            Endpoint = new Uri($"{model.BaseUrl.TrimEnd('/')}/"),
            NetworkTimeout = model.Timeout,
            RetryPolicy = new ClientRetryPolicy(maxRetries: 0)
        };

        return new OpenAIClient(credential, clientOptions).GetChatClient(model.Name).AsIChatClient();
    }

    private static void AddLanguageModel(this IServiceCollection services, IConfiguration configuration)
    {
        services.ValidateAndConfigure<ModelOptions, ModelOptionsValidator>(configuration, ModelOptions.SectionName);
        services.AddHttpClient<ILanguageModel, OpenAiCompatibleModel>((provider, client) =>
        {
            var model = provider.GetRequiredService<IOptions<ModelOptions>>().Value;
            client.BaseAddress = new Uri($"{model.BaseUrl.TrimEnd('/')}/");
            client.Timeout = model.Timeout;
            client.MaxResponseContentBufferSize = MaxModelResponseBytes;
            if (!string.IsNullOrWhiteSpace(model.ApiKey))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, model.ApiKey);
            }
        });
    }
}
