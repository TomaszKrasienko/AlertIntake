namespace AlertIntake.Application.Alerts.DTOs;

public sealed record IntakeResultDto(int Created, int Duplicates, int Ignored);
