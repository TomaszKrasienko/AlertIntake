using AlertIntake.Api.Common.Mappers;
using AlertIntake.Api.Logs.DTOs;
using AlertIntake.Application.Common;
using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.DTOs;

namespace AlertIntake.Api.Logs.Mappers;

public static class LogsMappingExtensions
{
    public static LogsResponseDto ToResponse(this LogsDto logs) =>
        new(logs.Entries.Select(entry => new LogEntryResponseDto(entry.Timestamp, entry.Level, entry.Message)).ToArray(),
            logs.Truncated);

    public static IResult ToLogsProblem(this ErrorDto error)
    {
        if (!string.Equals(error.Code, LogErrors.SourceUnavailableCode, StringComparison.Ordinal))
        {
            return error.ToValidationProblem();
        }

        return Results.Problem(
            error.Message,
            statusCode: StatusCodes.Status503ServiceUnavailable,
            extensions: new Dictionary<string, object?>(StringComparer.Ordinal) { ["code"] = error.Code });
    }
}
