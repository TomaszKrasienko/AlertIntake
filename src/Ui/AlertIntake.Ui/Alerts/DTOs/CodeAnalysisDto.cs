namespace AlertIntake.Ui.Alerts.DTOs;

/// <summary>Cause found in the code, as stated by the model: untrusted text.</summary>
public sealed record CodeAnalysisDto(string Description, IReadOnlyList<CodeLocationDto> Locations);
