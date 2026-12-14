using AlertIntake.Application.Alerts;
using AlertIntake.Application.Alerts.DTOs.Validators;
using AlertIntake.Application.Alerts.Services;
using AlertIntake.Application.Alerts.Services.Implementations;
using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Incidents.Services;
using AlertIntake.Application.Incidents.Services.Implementations;
using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.Services;
using AlertIntake.Application.Logs.Services.Implementations;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AlertIntake.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssemblyContaining<AlertBatchValidator>(ServiceLifetime.Singleton);
        services.AddSingleton<IIncidentRepository, InMemoryIncidentRepository>();
        services.AddSingleton<IIncidentQueue, InMemoryIncidentQueue>();
        services.AddSingleton<IAlertIntakeService, AlertIntakeService>();
        services.AddSingleton<IIncidentQueryService, IncidentQueryService>();
        services.AddOptions<LogOptions>().ValidateWithFluentValidation();
        services.AddSingleton<LogRedactor>();
        services.AddSingleton<LogTrimmer>();
        services.AddTransient<ILogRetrievalService, LogRetrievalService>();
        // transient like the log retrieval it uses, which holds an HttpClient
        services.AddTransient<IEvidenceCollector, EvidenceCollector>();
        return services;
    }
}
