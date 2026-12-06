using AlertIntake.Application.Common;
using OneOf;

namespace AlertIntake.Application.Alerts;

public interface IAlertIntakeService
{
    OneOf<IntakeResult, ErrorDto> Intake(AlertBatch batch);
}
