using AlertIntake.Application.Common;
using AlertIntake.Application.Logs.DTOs;
using OneOf;

namespace AlertIntake.Application.Logs.Services;

public interface ILogRetrievalService
{
    /// <summary>Returns redacted and size-limited logs of a service around a moment.</summary>
    Task<OneOf<LogsDto, ErrorDto>> GetAsync(GetLogsDto request, CancellationToken cancellationToken);
}
