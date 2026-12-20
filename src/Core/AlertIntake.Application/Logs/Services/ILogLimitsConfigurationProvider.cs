using AlertIntake.Application.Logs.Enums;

namespace AlertIntake.Application.Logs.Services;

/// <summary>Gives the limits for reading logs; the values come from the configuration.</summary>
public interface ILogLimitsConfigurationProvider
{
    TimeSpan GetWindowBefore();

    TimeSpan GetWindowAfter();

    LogSeverity GetMinimumLevel();

    int GetMaxLines();

    int GetMaxLineLength();

    int GetMaxBytes();
}
