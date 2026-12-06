namespace AlertIntake.Application.Common;

/// <summary>Expected failure returned instead of thrown (see architecture.md).</summary>
public sealed record ErrorDto(string Code, string Message, IReadOnlyDictionary<string, string[]> Details);
