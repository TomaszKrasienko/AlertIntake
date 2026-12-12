using AlertIntake.Application.Alerts.DTOs;
using AlertIntake.Application.Alerts.Enums;
using AlertIntake.Application.Common;
using AlertIntake.Application.Common.Mappers;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Incidents.Services;
using FluentValidation;
using OneOf;

namespace AlertIntake.Application.Alerts.Services.Implementations;

public sealed class AlertIntakeService(
    IIncidentRepository repository,
    IValidator<AlertBatchDto> validator,
    TimeProvider clock,
    IIncidentQueue queue) : IAlertIntakeService
{
    public OneOf<IntakeResultDto, ErrorDto> Intake(AlertBatchDto batch)
    {
        var validation = validator.Validate(batch);
        if (!validation.IsValid)
        {
            return validation.ToErrorDto(AlertErrors.InvalidBatchCode, "Alert batch is invalid.");
        }

        int created = 0, duplicates = 0, ignored = 0;
        var now = clock.GetUtcNow();

        foreach (var alert in batch.Alerts)
        {
            if (alert.Status == AlertStatus.Resolved)
            {
                ignored++;
                continue;
            }

            var incident = Incident.Create(alert.Fingerprint, alert.Labels, alert.Annotations,
                alert.StartsAt, alert.GeneratorUrl, now);

            if (repository.TryAddOpen(incident))
            {
                queue.Enqueue(incident.Id);
                created++;
            }
            else
            {
                duplicates++;
            }
        }

        return new IntakeResultDto(created, duplicates, ignored);
    }
}
