namespace AlertIntake.Application.Incidents;

/// <summary>One redacted log line kept as evidence. Content is untrusted input.</summary>
public sealed record EvidenceEntry(DateTimeOffset Timestamp, string Level, string Message);
