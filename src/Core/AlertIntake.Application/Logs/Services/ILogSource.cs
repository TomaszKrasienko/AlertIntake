using AlertIntake.Application.Common;
using AlertIntake.Application.Logs.DTOs;
using OneOf;

namespace AlertIntake.Application.Logs.Services;

/// <summary>Read-only log provider (e.g. Seq). Failures are returned with <see cref="LogErrors.SourceUnavailableCode"/>.</summary>
public interface ILogSource
{
    Task<OneOf<LogBatchDto, ErrorDto>> QueryAsync(LogQueryDto query, CancellationToken cancellationToken);
}
