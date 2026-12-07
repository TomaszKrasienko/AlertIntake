namespace AlertIntake.Ui.Testing.DTOs;

/// <summary>Problem details returned by the API for a rejected alert batch (validation problem with a <c>code</c> extension).</summary>
public sealed record ProblemResponseDto(
    string? Title,
    string? Detail,
    string? Code,
    IReadOnlyDictionary<string, string[]>? Errors);
