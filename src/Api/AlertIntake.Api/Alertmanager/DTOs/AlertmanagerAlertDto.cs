using System.Text.Json.Serialization;
using AlertIntake.Application.Alerts.Enums;

namespace AlertIntake.Api.Alertmanager.DTOs;

/// <summary>Single alert in an Alertmanager webhook payload. Content is untrusted input.</summary>
public sealed record AlertmanagerAlertDto(
    [property: JsonConverter(typeof(JsonStringEnumConverter<AlertStatus>))] AlertStatus Status,
    string? Fingerprint,
    IReadOnlyDictionary<string, string>? Labels,
    IReadOnlyDictionary<string, string>? Annotations,
    DateTimeOffset StartsAt,
    [property: JsonPropertyName("generatorURL")] string? GeneratorUrl);
