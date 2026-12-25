namespace AlertIntake.Application.Incidents.DTOs;

public sealed record CodeLocationDto(string Path, int StartLine, int EndLine);
