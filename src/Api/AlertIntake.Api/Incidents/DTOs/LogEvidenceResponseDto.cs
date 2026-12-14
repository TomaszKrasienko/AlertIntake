using AlertIntake.Api.Logs.DTOs;

namespace AlertIntake.Api.Incidents.DTOs;

/// <param name="Status">Collected, NoLogsFound or NotCollectable.</param>
/// <param name="Reason">Why nothing could be collected; set only for NotCollectable.</param>
/// <param name="Entries">Redacted entries, newest first. Content is untrusted.</param>
public sealed record LogEvidenceResponseDto(
    string Status,
    string? Reason,
    IReadOnlyList<LogEntryResponseDto> Entries,
    bool Truncated,
    DateTimeOffset CollectedAt);
