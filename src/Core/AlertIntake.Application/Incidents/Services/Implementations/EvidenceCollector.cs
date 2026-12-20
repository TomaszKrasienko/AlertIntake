using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents.Mappers;
using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Services;
using OneOf;

namespace AlertIntake.Application.Incidents.Services.Implementations;

public sealed class EvidenceCollector(
    IIncidentRepository repository,
    ILogRetrievalService logRetrievalService,
    TimeProvider clock) : IEvidenceCollector
{
    private const string ServiceLabel = "service";
    private const string EnvironmentLabel = "environment";
    private const string ServiceLabelMissingMessage = $"Label '{ServiceLabel}' is missing.";

    public async Task<OneOf<Incident, ErrorDto>> CollectAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        var incident = repository.GetById(incidentId);
        if (incident is null)
        {
            return Error(IncidentErrors.NotFoundCode, IncidentErrors.NotFoundMessage);
        }

        if (!incident.Labels.TryGetValue(ServiceLabel, out var service) || string.IsNullOrWhiteSpace(service))
        {
            return Save(incident, NotCollectable(incident, ServiceLabelMissingMessage));
        }

        var request = new GetLogsDto(service, incident.Labels.GetValueOrDefault(EnvironmentLabel), incident.StartsAt);
        var outcome = await logRetrievalService.GetAsync(request, cancellationToken).ConfigureAwait(false);

        if (outcome.TryPickT1(out var error, out var logs))
        {
            var rejected = string.Equals(error.Code, LogErrors.InvalidRequestCode, StringComparison.Ordinal);
            return Save(incident, rejected
                ? NotCollectable(incident, string.Join(' ', error.Details.SelectMany(detail => detail.Value)))
                : incident.MarkNeedsHuman(error.Message));
        }

        var evidence = logs.Entries.Count == 0
            ? LogEvidence.NoLogsFound(clock.GetUtcNow())
            : LogEvidence.Collected(logs.Entries.ToEvidenceEntries(), logs.Truncated, clock.GetUtcNow());

        return Save(incident, incident.WithEvidence(evidence));
    }

    private Incident NotCollectable(Incident incident, string reason) =>
        incident.WithEvidence(LogEvidence.NotCollectable(reason, clock.GetUtcNow()));

    private OneOf<Incident, ErrorDto> Save(Incident current, Incident updated)
    {
        if (!repository.TryReplace(current, updated))
        {
            return Error(IncidentErrors.ConcurrentUpdateCode, IncidentErrors.ConcurrentUpdateMessage);
        }

        return updated;
    }

    private static ErrorDto Error(string code, string message) =>
        new(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal));
}
