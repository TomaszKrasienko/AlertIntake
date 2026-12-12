namespace AlertIntake.Application.Logs.DTOs;

/// <summary>Raw logs from a provider: not redacted and not limited yet.</summary>
public sealed record LogBatchDto(IReadOnlyList<LogEntryDto> Entries);
