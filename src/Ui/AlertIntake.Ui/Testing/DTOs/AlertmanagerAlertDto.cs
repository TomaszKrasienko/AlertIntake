using System.Text.Json.Serialization;

namespace AlertIntake.Ui.Testing.DTOs;

/// <summary>Single alert in an Alertmanager webhook payload sent to the API.</summary>
public sealed record AlertmanagerAlertDto(
    string Status,
    string Fingerprint,
    IReadOnlyDictionary<string, string> Labels,
    IReadOnlyDictionary<string, string> Annotations,
    DateTimeOffset StartsAt,
    [property: JsonPropertyName("generatorURL")] string GeneratorUrl);
