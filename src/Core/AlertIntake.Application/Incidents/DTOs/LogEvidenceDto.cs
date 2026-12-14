using AlertIntake.Application.Incidents.Enums;
using AlertIntake.Application.Logs.DTOs;

namespace AlertIntake.Application.Incidents.DTOs;

public sealed record LogEvidenceDto(
    EvidenceStatus Status,
    string? Reason,
    IReadOnlyList<LogEntryDto> Entries,
    bool Truncated,
    DateTimeOffset CollectedAt);
