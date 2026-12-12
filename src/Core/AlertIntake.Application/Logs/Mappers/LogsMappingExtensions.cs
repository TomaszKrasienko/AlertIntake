using AlertIntake.Application.Logs.DTOs;

namespace AlertIntake.Application.Logs.Mappers;

public static class LogsMappingExtensions
{
    /// <summary>Asks for one line over the limit, so that "there was more" can be told from "exactly at the limit".</summary>
    public static LogQueryDto ToLogQuery(this GetLogsDto request, LogOptions options) =>
        new(request.Service,
            request.Environment,
            request.At - options.WindowBefore,
            request.At + options.WindowAfter,
            options.MinimumLevel,
            options.MaxLines + 1);
}
