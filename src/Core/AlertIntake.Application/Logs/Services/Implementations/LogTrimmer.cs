using System.Text;
using AlertIntake.Application.Logs.DTOs;

namespace AlertIntake.Application.Logs.Services.Implementations;

/// <summary>Keeps the newest entries within the configured line and size limits.</summary>
public sealed class LogTrimmer(ILogLimitsConfigurationProvider logLimitsConfigurationProvider)
{
    public LogsDto Trim(IReadOnlyList<LogEntryDto> entries)
    {
        var maxLines = logLimitsConfigurationProvider.GetMaxLines();
        var maxLineLength = logLimitsConfigurationProvider.GetMaxLineLength();
        var maxBytes = logLimitsConfigurationProvider.GetMaxBytes();
        var kept = new List<LogEntryDto>();
        var bytes = 0;
        var truncated = entries.Count > maxLines;

        foreach (var entry in entries.OrderByDescending(entry => entry.Timestamp).Take(maxLines))
        {
            var line = entry;
            if (line.Message.Length > maxLineLength)
            {
                line = line with { Message = line.Message[..maxLineLength] };
                truncated = true;
            }

            bytes += Encoding.UTF8.GetByteCount(line.Message);
            if (bytes > maxBytes)
            {
                truncated = true;
                break;
            }

            kept.Add(line);
        }

        return new LogsDto(kept, truncated);
    }
}
