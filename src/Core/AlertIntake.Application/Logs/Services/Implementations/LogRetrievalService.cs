using AlertIntake.Application.Common;
using AlertIntake.Application.Common.Mappers;
using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Mappers;
using FluentValidation;
using OneOf;

namespace AlertIntake.Application.Logs.Services.Implementations;

public sealed class LogRetrievalService(
    ILogSource source,
    IValidator<GetLogsDto> validator,
    LogRedactor redactor,
    LogTrimmer trimmer,
    ILogLimitsConfigurationProvider logLimitsConfigurationProvider) : ILogRetrievalService
{
    public async Task<OneOf<LogsDto, ErrorDto>> GetAsync(GetLogsDto request, CancellationToken cancellationToken)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            return validation.ToErrorDto(LogErrors.InvalidRequestCode, "Log request is invalid.");
        }

        var outcome = await source.QueryAsync(request.ToLogQuery(logLimitsConfigurationProvider), cancellationToken).ConfigureAwait(false);
        if (outcome.TryPickT1(out var error, out var batch))
        {
            return error;
        }

        // redact before trimming: a cut secret might no longer match its pattern
        return trimmer.Trim(redactor.Redact(batch.Entries));
    }
}
