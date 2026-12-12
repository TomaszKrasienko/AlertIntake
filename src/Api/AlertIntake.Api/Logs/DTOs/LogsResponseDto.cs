namespace AlertIntake.Api.Logs.DTOs;

/// <param name="Entries">Redacted entries, newest first.</param>
/// <param name="Truncated">True when some logs were cut or left out because of the limits.</param>
public sealed record LogsResponseDto(IReadOnlyList<LogEntryResponseDto> Entries, bool Truncated);
