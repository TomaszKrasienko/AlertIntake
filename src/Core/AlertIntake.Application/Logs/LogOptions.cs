using AlertIntake.Application.Logs.Enums;

namespace AlertIntake.Application.Logs;

public sealed class LogOptions
{
    public const string SectionName = "Logs";

    public TimeSpan WindowBefore { get; set; } = TimeSpan.FromMinutes(15);
    public TimeSpan WindowAfter { get; set; } = TimeSpan.FromMinutes(5);
    public LogSeverity MinimumLevel { get; set; } = LogSeverity.Warning;
    public int MaxLines { get; set; } = 200;

    /// <summary>Maximum length of one message, in characters.</summary>
    public int MaxLineLength { get; set; } = 2_000;

    /// <summary>Maximum total size of all messages, in UTF-8 bytes.</summary>
    public int MaxBytes { get; set; } = 32_768;
}
