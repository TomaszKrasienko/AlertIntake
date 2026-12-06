using AlertIntake.Application.Alerts;
using AlertIntake.Application.Alerts.DTOs.Validators;
using AlertIntake.Application.Alerts.Services;
using AlertIntake.Application.Alerts.Services.Implementations;
using AlertIntake.Application.Incidents;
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
        services.AddSingleton<IAlertIntakeService, AlertIntakeService>();
        return services;
    }
}
