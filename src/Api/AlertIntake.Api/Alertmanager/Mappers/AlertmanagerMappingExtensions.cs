using AlertIntake.Api.Alertmanager.DTOs;
using AlertIntake.Application.Alerts;
using AlertIntake.Application.Alerts.DTOs;

namespace AlertIntake.Api.Alertmanager.Mappers;

public static class AlertmanagerMappingExtensions
{
    public static AlertBatchDto ToAlertBatch(this AlertmanagerWebhookRequestDto webhook) =>
        new((webhook.Alerts ?? []).Select(a => a.ToIncomingAlert()).ToList());

    public static IncomingAlertDto ToIncomingAlert(this AlertmanagerAlertDto alert) =>
        new(
            alert.Fingerprint ?? string.Empty,
            alert.Status,
            alert.Labels ?? new Dictionary<string, string>(StringComparer.Ordinal),
            alert.Annotations ?? new Dictionary<string, string>(StringComparer.Ordinal),
            alert.StartsAt,
            alert.GeneratorUrl);
}
