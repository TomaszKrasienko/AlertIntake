namespace AlertIntake.Infrastructure.SourceCode.DTOs;

public sealed record GitCommandDto(IReadOnlyList<string> Arguments, IReadOnlyDictionary<string, string> Environment);
