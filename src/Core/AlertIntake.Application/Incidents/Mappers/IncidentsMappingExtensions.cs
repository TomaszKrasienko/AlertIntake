using AlertIntake.Application.Incidents.DTOs;
using AlertIntake.Application.Logs.DTOs;

namespace AlertIntake.Application.Incidents.Mappers;

public static class IncidentsMappingExtensions
{
    public static IncidentDto ToDto(this Incident incident) =>
        new(
            incident.Id,
            incident.Fingerprint,
            incident.Status,
            incident.Labels,
            incident.Annotations,
            incident.StartsAt,
            incident.GeneratorUrl,
            incident.CreatedAt,
            incident.NeedsHumanReason,
            incident.Evidence?.ToDto(),
            incident.Diagnosis,
            incident.CodeAnalysis?.ToDto());

    private static CodeAnalysisDto ToDto(this CodeAnalysisResult codeAnalysis) =>
        new(
            codeAnalysis.Description,
            codeAnalysis.Locations.Select(location => new CodeLocationDto(location.Path, location.StartLine, location.EndLine)).ToArray());

    private static LogEvidenceDto ToDto(this LogEvidence evidence) =>
        new(
            evidence.Status,
            evidence.Reason,
            evidence.Entries.Select(entry => new LogEntryDto(entry.Timestamp, entry.Level, entry.Message)).ToArray(),
            evidence.Truncated,
            evidence.CollectedAt);

    public static IReadOnlyList<EvidenceEntry> ToEvidenceEntries(this IReadOnlyList<LogEntryDto> entries) =>
        entries.Select(entry => new EvidenceEntry(entry.Timestamp, entry.Level, entry.Message)).ToArray();
}
