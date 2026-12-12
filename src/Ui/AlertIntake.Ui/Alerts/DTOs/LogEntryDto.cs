namespace AlertIntake.Ui.Alerts.DTOs;

public sealed record LogEntryDto(DateTimeOffset Timestamp, string Level, string Message);
