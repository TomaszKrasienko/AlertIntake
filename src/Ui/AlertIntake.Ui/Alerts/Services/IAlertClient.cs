using AlertIntake.Ui.Alerts.DTOs;
using AlertIntake.Ui.Common;
using OneOf;

namespace AlertIntake.Ui.Alerts.Services;

public interface IAlertClient
{
    Task<OneOf<IReadOnlyList<AlertDto>, ErrorDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<OneOf<AlertDetailsDto, ErrorDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
