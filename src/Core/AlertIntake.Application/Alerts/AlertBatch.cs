namespace AlertIntake.Application.Alerts;

public sealed record AlertBatch(IReadOnlyList<IncomingAlert> Alerts);
