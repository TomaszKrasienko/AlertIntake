using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Services;

namespace AlertIntake.Application.Logs.Mappers;

public static class LogsMappingExtensions
{
    /// <summary>Asks for one line over the limit, so that "there was more" can be told from "exactly at the limit".</summary>
    public static LogQueryDto ToLogQuery(this GetLogsDto request, ILogLimitsConfigurationProvider logLimitsConfigurationProvider)
        => new(request.Service,
            request.Environment,
            request.At - logLimitsConfigurationProvider.GetWindowBefore(),
            request.At + logLimitsConfigurationProvider.GetWindowAfter(),
            logLimitsConfigurationProvider.GetMinimumLevel(),
            logLimitsConfigurationProvider.GetMaxLines() + 1);
}
