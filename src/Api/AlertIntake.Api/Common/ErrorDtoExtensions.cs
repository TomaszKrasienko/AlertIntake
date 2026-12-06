using AlertIntake.Application.Common;

namespace AlertIntake.Api.Common;

public static class ErrorDtoExtensions
{
    public static IResult ToValidationProblem(this ErrorDto error) =>
        Results.ValidationProblem(
            error.Details,
            error.Message,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
}
