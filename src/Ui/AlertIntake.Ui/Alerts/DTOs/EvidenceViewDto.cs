using AlertIntake.Ui.Alerts.Enums;

namespace AlertIntake.Ui.Alerts.DTOs;

/// <summary>What the Evidence section shows. Reason and entries are untrusted text.</summary>
public sealed record EvidenceViewDto(
    EvidenceViewState State,
    string? Reason,
    IReadOnlyList<LogEntryDto> Entries,
    bool Truncated);
