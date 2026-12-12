using AlertIntake.Ui.Alerts.Enums;
using AlertIntake.Ui.Common;

namespace AlertIntake.Ui.Alerts.DTOs;

public sealed record AlertListStateDto(AlertListStatus Status, IReadOnlyList<AlertDto> Alerts, ErrorDto? Error);
