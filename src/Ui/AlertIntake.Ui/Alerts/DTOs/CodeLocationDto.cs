namespace AlertIntake.Ui.Alerts.DTOs;

/// <summary>Lines of one file named by the model: untrusted text.</summary>
public sealed record CodeLocationDto(string Path, int StartLine, int EndLine);
