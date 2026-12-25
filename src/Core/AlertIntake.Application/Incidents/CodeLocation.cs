namespace AlertIntake.Application.Incidents;

/// <summary>Lines of one file, with a path relative to the analyzed code. Untrusted model output.</summary>
public sealed record CodeLocation(string Path, int StartLine, int EndLine);
