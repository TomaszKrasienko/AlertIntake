using AlertIntake.Application.Logs.Enums;
using AlertIntake.Application.Logs.Services;
using Microsoft.Extensions.Options;

namespace AlertIntake.Infrastructure.Logs.Services.Implementations;

public sealed class LogLimitsConfigurationProvider(IOptions<LogOptions> options) : ILogLimitsConfigurationProvider
{
    public TimeSpan GetWindowBefore()
        => options.Value.WindowBefore;

    public TimeSpan GetWindowAfter()
        => options.Value.WindowAfter;

    public LogSeverity GetMinimumLevel()
        => options.Value.MinimumLevel;

    public int GetMaxLines()
        => options.Value.MaxLines;

    public int GetMaxLineLength()
        => options.Value.MaxLineLength;

    public int GetMaxBytes()
        => options.Value.MaxBytes;
}
