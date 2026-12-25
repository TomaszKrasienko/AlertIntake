namespace AlertIntake.Ui.Alerts.DTOs;

/// <summary>A single saved alert with its evidence, as returned by the API.</summary>
public sealed record AlertDetailsDto(
    Guid Id,
    string Fingerprint,
    string Status,
    IReadOnlyDictionary<string, string> Labels,
    IReadOnlyDictionary<string, string> Annotations,
    DateTimeOffset StartsAt,
    string? GeneratorUrl,
    DateTimeOffset CreatedAt,
    string? NeedsHumanReason,
    LogEvidenceDto? Evidence,
    string? Diagnosis,
    CodeAnalysisDto? CodeAnalysis);
