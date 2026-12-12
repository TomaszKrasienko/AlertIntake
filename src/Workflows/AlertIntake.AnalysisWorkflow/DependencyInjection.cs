using AlertIntake.AnalysisWorkflow.Analysis.Executors;
using AlertIntake.AnalysisWorkflow.Analysis.Services;
using AlertIntake.AnalysisWorkflow.Analysis.Services.Implementations;
using AlertIntake.AnalysisWorkflow.Analysis.Workers;
using Microsoft.Extensions.DependencyInjection;

namespace AlertIntake.AnalysisWorkflow;

public static class DependencyInjection
{
    public static IServiceCollection AddAnalysisWorkflow(this IServiceCollection services)
    {
        services.AddSingleton<IncidentProcessor>();
        services.AddTransient<EvidenceExecutor>();
        services.AddTransient<IAnalysisRunner, AnalysisRunner>();
        services.AddHostedService<AnalysisWorker>();
        return services;
    }
}
