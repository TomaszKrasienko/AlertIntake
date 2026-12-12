namespace AlertIntake.Application.Logs.DTOs;

/// <summary>Redacted and size-limited logs, newest first.</summary>
public sealed record LogsDto(IReadOnlyList<LogEntryDto> Entries, bool Truncated);
