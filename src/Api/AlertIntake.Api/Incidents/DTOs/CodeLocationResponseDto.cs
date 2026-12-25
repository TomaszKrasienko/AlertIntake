namespace AlertIntake.Api.Incidents.DTOs;

public sealed record CodeLocationResponseDto(string Path, int StartLine, int EndLine);
