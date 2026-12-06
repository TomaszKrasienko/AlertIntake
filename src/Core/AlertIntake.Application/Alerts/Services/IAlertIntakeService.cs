using AlertIntake.Application.Alerts.DTOs;
using AlertIntake.Application.Common;
using OneOf;

namespace AlertIntake.Application.Alerts.Services;

public interface IAlertIntakeService
{
    OneOf<IntakeResultDto, ErrorDto> Intake(AlertBatchDto batch);
}
