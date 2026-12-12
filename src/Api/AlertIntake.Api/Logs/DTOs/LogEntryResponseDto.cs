namespace AlertIntake.Api.Logs.DTOs;

public sealed record LogEntryResponseDto(DateTimeOffset Timestamp, string Level, string Message);
