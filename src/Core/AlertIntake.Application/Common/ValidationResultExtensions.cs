using FluentValidation.Results;

namespace AlertIntake.Application.Common;

public static class ValidationResultExtensions
{
    public static ErrorDto ToErrorDto(this ValidationResult validation, string code, string message) =>
        new(code, message,
            validation.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
}
