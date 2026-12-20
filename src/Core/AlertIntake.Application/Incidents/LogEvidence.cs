using AlertIntake.Application.Incidents.Enums;

namespace AlertIntake.Application.Incidents;

/// <summary>Logs collected for an incident, or the reason why there are none.</summary>
public sealed class LogEvidence
{
    private const string CollectedWithoutEntriesMessage = "Collected evidence needs at least one entry.";

    public EvidenceStatus Status { get; }
    public IReadOnlyList<EvidenceEntry> Entries { get; }
    public bool Truncated { get; }
    public string? Reason { get; }
    public DateTimeOffset CollectedAt { get; }

    private LogEvidence(
        EvidenceStatus status,
        IReadOnlyList<EvidenceEntry> entries,
        bool truncated,
        string? reason,
        DateTimeOffset collectedAt)
    {
        Status = status;
        Entries = entries;
        Truncated = truncated;
        Reason = reason;
        CollectedAt = collectedAt;
    }

    public static LogEvidence Collected(IReadOnlyList<EvidenceEntry> entries, bool truncated, DateTimeOffset collectedAt)
    {
        if (entries.Count == 0)
        {
            throw new ArgumentException(CollectedWithoutEntriesMessage, nameof(entries));
        }

        return new LogEvidence(EvidenceStatus.Collected, entries, truncated, reason: null, collectedAt);
    }

    public static LogEvidence NoLogsFound(DateTimeOffset collectedAt) =>
        new(EvidenceStatus.NoLogsFound, [], truncated: false, reason: null, collectedAt);

    public static LogEvidence NotCollectable(string reason, DateTimeOffset collectedAt)
    {
        return new LogEvidence(EvidenceStatus.NotCollectable, [], truncated: false, reason, collectedAt);
    }
}
