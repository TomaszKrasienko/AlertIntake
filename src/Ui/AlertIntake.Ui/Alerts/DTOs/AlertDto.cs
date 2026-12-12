namespace AlertIntake.Ui.Alerts.DTOs;

/// <summary>A saved alert as returned by the API.</summary>
public sealed record AlertDto(
    Guid Id,
    string Fingerprint,
    string Status,
    IReadOnlyDictionary<string, string> Labels,
    IReadOnlyDictionary<string, string> Annotations,
    DateTimeOffset StartsAt,
    string? GeneratorUrl,
    DateTimeOffset CreatedAt);
