using AlertIntake.Ui.Alerts.DTOs;
using AlertIntake.Ui.Alerts.Enums;
using AlertIntake.Ui.Common;
using OneOf;

namespace AlertIntake.Ui.Alerts.Mappers;

public static class AlertsMappingExtensions
{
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

    private static string LabelOrDash(this AlertDto alert, string label) =>
        alert.Labels.TryGetValue(label, out var value) ? value : "-";
}
