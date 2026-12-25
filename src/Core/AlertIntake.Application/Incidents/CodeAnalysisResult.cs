namespace AlertIntake.Application.Incidents;

/// <summary>Where in the code the cause is and why. Untrusted model output.</summary>
public sealed record CodeAnalysisResult(string Description, IReadOnlyList<CodeLocation> Locations);
