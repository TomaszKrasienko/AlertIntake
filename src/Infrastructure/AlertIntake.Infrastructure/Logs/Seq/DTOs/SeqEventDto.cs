namespace AlertIntake.Infrastructure.Logs.Seq.DTOs;

/// <summary>Event returned by the Seq API. Seq leaves out the nullable properties when they are empty.</summary>
public sealed record SeqEventDto(DateTimeOffset Timestamp, string? Level, string? RenderedMessage, string? Exception);
