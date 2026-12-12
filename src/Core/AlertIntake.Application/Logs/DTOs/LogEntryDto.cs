namespace AlertIntake.Application.Logs.DTOs;

public sealed record LogEntryDto(DateTimeOffset Timestamp, string Level, string Message);
