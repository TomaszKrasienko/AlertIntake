namespace AlertIntake.Application.Alerts;

public sealed record IntakeResult(int Created, int Duplicates, int Ignored);
