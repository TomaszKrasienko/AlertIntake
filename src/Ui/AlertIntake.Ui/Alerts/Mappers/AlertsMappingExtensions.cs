using AlertIntake.Ui.Alerts.DTOs;
using AlertIntake.Ui.Alerts.Enums;
using AlertIntake.Ui.Common;
using OneOf;

namespace AlertIntake.Ui.Alerts.Mappers;

public static class AlertsMappingExtensions
{
    private const string OpenStatus = "Open";
    private const string NeedsHumanStatus = "NeedsHuman";

    public static AlertListStateDto ToListState(this OneOf<IReadOnlyList<AlertDto>, ErrorDto> outcome)
    {
        if (outcome.TryPickT1(out var error, out var alerts))
        {
            return new AlertListStateDto(AlertListStatus.Unavailable, [], error);
        }

        var status = alerts.Count == 0 ? AlertListStatus.Empty : AlertListStatus.Loaded;
        return new AlertListStateDto(status, alerts, null);
    }

    public static AlertRowDto ToRow(this AlertDto alert) =>
        new(
            alert.Id,
            alert.LabelOrDash("alertname"),
            alert.LabelOrDash("service"),
            alert.Status,
            alert.StartsAt,
            alert.CreatedAt);

    public static EvidenceViewDto ToEvidenceView(this AlertDetailsDto alert)
    {
        var evidence = alert.Evidence;

        // needing a human wins: it is what the reader has to act on
        if (string.Equals(alert.Status, NeedsHumanStatus, StringComparison.Ordinal))
        {
            return new EvidenceViewDto(EvidenceViewState.NeedsHuman, alert.NeedsHumanReason,
                evidence?.Entries ?? [], evidence?.Truncated ?? false);
        }

        if (evidence is null)
        {
            return new EvidenceViewDto(EvidenceViewState.NotCollectedYet, null, [], false);
        }

        var state = evidence.Status switch
        {
            "Collected" => EvidenceViewState.Collected,
            "NoLogsFound" => EvidenceViewState.NoLogsFound,
            _ => EvidenceViewState.NotCollectable
        };

        return new EvidenceViewDto(state, evidence.Reason, evidence.Entries, evidence.Truncated);
    }

    public static string ToDiagnosisText(this AlertDetailsDto alert)
    {
        if (alert.Diagnosis is not null)
        {
            return alert.Diagnosis;
        }

        return string.Equals(alert.Status, OpenStatus, StringComparison.Ordinal)
            ? "Not diagnosed yet. Select the alert again in a moment."
            : "No diagnosis.";
    }

    private static string LabelOrDash(this AlertDto alert, string label) =>
        alert.Labels.TryGetValue(label, out var value) ? value : "-";
}
