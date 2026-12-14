using System.Net.Http.Headers;
using AlertIntake.AnalysisWorkflow.Analysis.Executors;
using AlertIntake.AnalysisWorkflow.Analysis.Services;
using AlertIntake.AnalysisWorkflow.Analysis.Services.Implementations;
using AlertIntake.AnalysisWorkflow.Analysis.Workers;
using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services.Implementations;
using AlertIntake.AnalysisWorkflow.Diagnoses.Validators;
using AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible;
using AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.Validators;
using AlertIntake.Application.Common;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AlertIntake.AnalysisWorkflow;

public static class DependencyInjection
{
    private const long MaxModelResponseBytes = 1024 * 1024;

    public static IServiceCollection AddAnalysisWorkflow(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddLanguageModel(configuration);
        services.AddSingleton<IValidator<DiagnosisOptions>, DiagnosisOptionsValidator>();
        services.AddOptions<DiagnosisOptions>()
            .Bind(configuration.GetSection(DiagnosisOptions.SectionName))
            .ValidateWithFluentValidation();
        services.AddSingleton<IDiagnosisInstructionsProvider, DiagnosisInstructionsProvider>();
        services.AddSingleton<DiagnosisPromptFactory>();
        services.AddTransient<IDiagnosisService, DiagnosisService>();
        services.AddSingleton<IncidentProcessor>();
        services.AddTransient<EvidenceExecutor>();
        services.AddTransient<DiagnosisExecutor>();
        services.AddTransient<IAnalysisRunner, AnalysisRunner>();
        services.AddHostedService<AnalysisWorker>();
        return services;
    }

    private static void AddLanguageModel(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidator<ModelOptions>, ModelOptionsValidator>();
        services.AddOptions<ModelOptions>()
            .Bind(configuration.GetSection(ModelOptions.SectionName))
            .ValidateWithFluentValidation();
        services.AddHttpClient<ILanguageModel, OpenAiCompatibleModel>((provider, client) =>
        {
            var model = provider.GetRequiredService<IOptions<ModelOptions>>().Value;
            client.BaseAddress = new Uri($"{model.BaseUrl.TrimEnd('/')}/");
            client.Timeout = model.Timeout;
            client.MaxResponseContentBufferSize = MaxModelResponseBytes;
            if (!string.IsNullOrWhiteSpace(model.ApiKey))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", model.ApiKey);
            }
        });
    }
}
