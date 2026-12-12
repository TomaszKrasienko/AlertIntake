using System.Net;
using AlertIntake.Ui.Common.DTOs;

namespace AlertIntake.Ui.Common.Mappers;

public static class CommonMappingExtensions
{
    private static readonly IReadOnlyDictionary<string, string[]> NoDetails =
        new Dictionary<string, string[]>(StringComparer.Ordinal);

    public static ErrorDto ToErrorDto(this ProblemResponseDto? problem, HttpStatusCode statusCode, string fallbackCode)
    {
        var unexpectedMessage = $"API returned {(int)statusCode} ({statusCode}).";

        if (string.IsNullOrEmpty(problem?.Code))
        {
            return new ErrorDto(fallbackCode, unexpectedMessage, NoDetails);
        }

        return new ErrorDto(
            problem.Code,
            problem.Detail ?? problem.Title ?? unexpectedMessage,
            problem.Errors ?? NoDetails);
    }
}
