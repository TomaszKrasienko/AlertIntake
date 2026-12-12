using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using AlertIntake.Application.Common;
using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Services;
using AlertIntake.Infrastructure.Logs.Seq.DTOs;
using AlertIntake.Infrastructure.Logs.Seq.Mappers;
using Microsoft.Extensions.Options;
using OneOf;

namespace AlertIntake.Infrastructure.Logs.Seq;

/// <summary>Reads logs from the Seq HTTP API. Error messages never contain the URL, the API key or the response body.</summary>
public sealed class SeqLogSource(HttpClient httpClient, IOptions<SeqOptions> options) : ILogSource
{
    public async Task<OneOf<LogBatchDto, ErrorDto>> QueryAsync(LogQueryDto query, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(ToRequestUri(query), cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return Unavailable($"Seq returned HTTP {((int)response.StatusCode).ToString(CultureInfo.InvariantCulture)}.");
            }

            var events = await response.Content.ReadFromJsonAsync<IReadOnlyList<SeqEventDto>>(cancellationToken).ConfigureAwait(false) ?? [];
            return new LogBatchDto(events.Select(seqEvent => seqEvent.ToLogEntry()).ToArray());
        }
        catch (HttpRequestException)
        {
            return Unavailable("Seq request failed.");
        }
        catch (JsonException)
        {
            return Unavailable("Seq returned an unreadable response.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Unavailable("Seq did not respond in time.");
        }
    }

    private string ToRequestUri(LogQueryDto query)
    {
        var filter = Uri.EscapeDataString(query.ToSeqFilter(options.Value));
        var from = Uri.EscapeDataString(ToUtcText(query.From));
        var to = Uri.EscapeDataString(ToUtcText(query.To));
        var count = query.MaxLines.ToString(CultureInfo.InvariantCulture);
        return $"api/events?filter={filter}&fromDateUtc={from}&toDateUtc={to}&count={count}&render=true";
    }

    private static string ToUtcText(DateTimeOffset moment) => moment.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

    private static ErrorDto Unavailable(string message) =>
        new(LogErrors.SourceUnavailableCode, message, new Dictionary<string, string[]>(StringComparer.Ordinal));
}
