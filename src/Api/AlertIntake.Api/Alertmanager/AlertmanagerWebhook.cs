using System.Text.Json.Serialization;
using AlertIntake.Application.Alerts;

namespace AlertIntake.Api.Alertmanager;

/// <summary>Alertmanager webhook payload (version 4). Content is untrusted input.</summary>
public sealed record AlertmanagerWebhook(
    string? Version,
    string? GroupKey,
    string? Status,
    string? Receiver,
    IReadOnlyList<AlertmanagerAlert>? Alerts)
{
    public AlertBatch ToAlertBatch() =>
        new((Alerts ?? []).Select(a => a.ToIncomingAlert()).ToList());
}

public sealed record AlertmanagerAlert(
    [property: JsonConverter(typeof(JsonStringEnumConverter<AlertStatus>))] AlertStatus Status,
    string? Fingerprint,
    IReadOnlyDictionary<string, string>? Labels,
    IReadOnlyDictionary<string, string>? Annotations,
    DateTimeOffset StartsAt,
    [property: JsonPropertyName("generatorURL")] string? GeneratorUrl)
{
    public IncomingAlert ToIncomingAlert() =>
        new(
            Fingerprint ?? string.Empty,
            Status,
            Labels ?? new Dictionary<string, string>(),
            Annotations ?? new Dictionary<string, string>(),
            StartsAt,
            GeneratorUrl);
}
