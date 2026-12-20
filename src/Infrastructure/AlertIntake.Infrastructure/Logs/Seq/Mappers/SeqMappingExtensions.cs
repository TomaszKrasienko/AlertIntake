using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Enums;
using AlertIntake.Infrastructure.Logs.Seq.DTOs;

namespace AlertIntake.Infrastructure.Logs.Seq.Mappers;

public static class SeqMappingExtensions
{
    /// <summary>Name of the Fatal level in logs sent by .NET through OpenTelemetry.</summary>
    private const string CriticalLevel = "Critical";
    private const string FilterSeparator = " and ";
    private const string LevelSeparator = ", ";

    /// <summary>Builds a Seq filter. Values need no escaping: the request validator allows only safe characters.</summary>
    public static string ToSeqFilter(this LogQueryDto query, SeqOptions options)
    {
        var levels = Enum.GetValues<LogSeverity>()
            .Where(level => level >= query.MinimumLevel)
            .Select(level => level.ToString())
            .Append(CriticalLevel)
            .Select(level => $"'{level}'");

        var conditions = new List<string> { $"{options.ServiceProperty} = '{query.Service}'" };
        if (query.Environment is not null)
        {
            conditions.Add($"{options.EnvironmentProperty} = '{query.Environment}'");
        }

        conditions.Add($"@Level in [{string.Join(LevelSeparator, levels)}]");
        return string.Join(FilterSeparator, conditions);
    }

    /// <summary>Seq leaves out the level of informational events.</summary>
    public static LogEntryDto ToLogEntry(this SeqEventDto seqEvent)
    {
        var message = seqEvent.RenderedMessage ?? string.Empty;
        if (!string.IsNullOrEmpty(seqEvent.Exception))
        {
            message = $"{message}\n{seqEvent.Exception}";
        }

        return new LogEntryDto(seqEvent.Timestamp, seqEvent.Level ?? nameof(LogSeverity.Information), message);
    }
}
