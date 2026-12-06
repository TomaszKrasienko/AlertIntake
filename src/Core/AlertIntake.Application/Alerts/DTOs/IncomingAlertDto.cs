using AlertIntake.Application.Alerts.Enums;

namespace AlertIntake.Application.Alerts.DTOs;

public sealed record IncomingAlertDto(
    string Fingerprint,
    AlertStatus Status,
    IReadOnlyDictionary<string, string> Labels,
    IReadOnlyDictionary<string, string> Annotations,
    DateTimeOffset StartsAt,
    string? GeneratorUrl);
