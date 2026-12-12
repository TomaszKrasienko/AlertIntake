using AlertIntake.Application.Logs.Enums;

namespace AlertIntake.Application.Logs.DTOs;

/// <summary>Provider-neutral log query. Service and environment contain only safe characters.</summary>
public sealed record LogQueryDto(
    string Service,
    string? Environment,
    DateTimeOffset From,
    DateTimeOffset To,
    LogSeverity MinimumLevel,
    int MaxLines);
