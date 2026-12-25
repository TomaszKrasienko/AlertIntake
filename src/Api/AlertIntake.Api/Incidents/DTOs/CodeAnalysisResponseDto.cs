namespace AlertIntake.Api.Incidents.DTOs;

public sealed record CodeAnalysisResponseDto(string Description, IReadOnlyList<CodeLocationResponseDto> Locations);
