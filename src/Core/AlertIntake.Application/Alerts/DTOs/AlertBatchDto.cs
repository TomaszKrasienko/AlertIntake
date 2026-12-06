namespace AlertIntake.Application.Alerts.DTOs;

public sealed record AlertBatchDto(IReadOnlyList<IncomingAlertDto> Alerts);
