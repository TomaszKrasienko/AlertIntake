using System.Text;
using AlertIntake.Application.Logs.DTOs;
using Microsoft.Extensions.Options;

namespace AlertIntake.Application.Logs.Services.Implementations;

/// <summary>Keeps the newest entries within the configured line and size limits.</summary>
public sealed class LogTrimmer(IOptions<LogOptions> options)
{
    public LogsDto Trim(IReadOnlyList<LogEntryDto> entries)
    {
        var limits = options.Value;
        var kept = new List<LogEntryDto>();
        var bytes = 0;
        var truncated = entries.Count > limits.MaxLines;

        foreach (var entry in entries.OrderByDescending(entry => entry.Timestamp).Take(limits.MaxLines))
        {
            var line = entry;
            if (line.Message.Length > limits.MaxLineLength)
            {
                line = line with { Message = line.Message[..limits.MaxLineLength] };
                truncated = true;
            }

            bytes += Encoding.UTF8.GetByteCount(line.Message);
            if (bytes > limits.MaxBytes)
            {
                truncated = true;
                break;
            }

            kept.Add(line);
        }

        return new LogsDto(kept, truncated);
    }
}
