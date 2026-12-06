using FluentValidation.Results;

namespace AlertIntake.Application.Common.Mappers;

public static class CommonMappingExtensions
{
    public static ErrorDto ToErrorDto(this ValidationResult validation, string code, string message) =>
        new(code, message,
            validation.Errors
                .GroupBy(e => e.PropertyName, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray(), StringComparer.Ordinal));
}
