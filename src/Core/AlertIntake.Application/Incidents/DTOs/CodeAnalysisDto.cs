namespace AlertIntake.Application.Incidents.DTOs;

public sealed record CodeAnalysisDto(string Description, IReadOnlyList<CodeLocationDto> Locations);
