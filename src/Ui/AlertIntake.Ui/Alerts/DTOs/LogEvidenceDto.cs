namespace AlertIntake.Ui.Alerts.DTOs;

public sealed record LogEvidenceDto(
    string Status,
    string? Reason,
    IReadOnlyList<LogEntryDto> Entries,
    bool Truncated,
    DateTimeOffset CollectedAt);
