using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents;
using FluentValidation;
using OneOf;

namespace AlertIntake.Application.Alerts;

public sealed class AlertIntakeService(
    IIncidentRepository repository,
    IValidator<AlertBatch> validator,
    TimeProvider clock) : IAlertIntakeService
{
    public OneOf<IntakeResult, ErrorDto> Intake(AlertBatch batch)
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
                created++;
            }
            else
            {
                duplicates++;
            }
        }

        return new IntakeResult(created, duplicates, ignored);
    }
}
