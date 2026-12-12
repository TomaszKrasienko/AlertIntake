namespace AlertIntake.Ui.Common.DTOs;

/// <summary>Problem details returned by the API (with a <c>code</c> extension).</summary>
public sealed record ProblemResponseDto(
    string? Title,
    string? Detail,
    string? Code,
    IReadOnlyDictionary<string, string[]>? Errors);
