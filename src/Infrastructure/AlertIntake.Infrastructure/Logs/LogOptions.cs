using AlertIntake.Application.Logs.Enums;

namespace AlertIntake.Infrastructure.Logs;

public sealed record LogOptions
{
    public const string SectionName = "Logs";

    public TimeSpan WindowBefore { get; init; } = TimeSpan.FromMinutes(15);
    public TimeSpan WindowAfter { get; init; } = TimeSpan.FromMinutes(5);
    public LogSeverity MinimumLevel { get; init; } = LogSeverity.Warning;
    public int MaxLines { get; init; } = 200;

    /// <summary>Maximum length of one message, in characters.</summary>
    public int MaxLineLength { get; init; } = 2_000;

    /// <summary>Maximum total size of all messages, in UTF-8 bytes.</summary>
    public int MaxBytes { get; init; } = 32_768;
}
