namespace AlertIntake.Api.Alertmanager.DTOs;

/// <summary>Alertmanager webhook payload (version 4). Content is untrusted input.</summary>
public sealed record AlertmanagerWebhookRequestDto(
    string? Version,
    string? GroupKey,
    string? Status,
    string? Receiver,
    IReadOnlyList<AlertmanagerAlertDto>? Alerts);
