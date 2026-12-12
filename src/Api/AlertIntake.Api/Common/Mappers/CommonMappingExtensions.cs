using AlertIntake.Application.Common;

namespace AlertIntake.Api.Common.Mappers;

public static class CommonMappingExtensions
{
    public static IResult ToValidationProblem(this ErrorDto error) =>
        Results.ValidationProblem(
            error.Details,
            error.Message,
            extensions: new Dictionary<string, object?>(StringComparer.Ordinal) { ["code"] = error.Code });

    public static IResult ToNotFoundProblem(this ErrorDto error) =>
        Results.Problem(
            error.Message,
            statusCode: StatusCodes.Status404NotFound,
            extensions: new Dictionary<string, object?>(StringComparer.Ordinal) { ["code"] = error.Code });
}
