namespace AlertIntake.Ui.Testing.DTOs;

/// <summary>Alertmanager webhook payload (version 4) sent to the API.</summary>
public sealed record AlertmanagerWebhookRequestDto(
    string Version,
    string GroupKey,
    string Status,
    string Receiver,
    IReadOnlyList<AlertmanagerAlertDto> Alerts);
