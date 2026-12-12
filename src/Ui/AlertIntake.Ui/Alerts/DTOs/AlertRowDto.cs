namespace AlertIntake.Ui.Alerts.DTOs;

public sealed record AlertRowDto(
    Guid Id,
    string AlertName,
    string Service,
    string Status,
    DateTimeOffset StartsAt,
    DateTimeOffset CreatedAt);
