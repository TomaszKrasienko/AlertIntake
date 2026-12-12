namespace AlertIntake.Application.Logs.DTOs;

/// <summary>Request for the logs of a service around a moment.</summary>
public sealed record GetLogsDto(string Service, string? Environment, DateTimeOffset At);
