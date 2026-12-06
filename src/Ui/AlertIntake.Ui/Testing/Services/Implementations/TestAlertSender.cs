using System.Net.Http.Json;
using System.Text.Json;
using AlertIntake.Ui.Common;
using AlertIntake.Ui.Testing.DTOs;
using OneOf;

namespace AlertIntake.Ui.Testing.Services.Implementations;

public sealed class TestAlertSender(HttpClient httpClient) : ITestAlertSender
{
    private const string Endpoint = "alerts/alertmanager";

    private static readonly IReadOnlyDictionary<string, string[]> NoDetails =
        new Dictionary<string, string[]>(StringComparer.Ordinal);

    public async Task<OneOf<SendAlertResultDto, ErrorDto>> SendAsync(
        AlertmanagerWebhookRequestDto webhook,
        CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await httpClient.PostAsJsonAsync(Endpoint, webhook, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            return new ErrorDto(TestingErrors.ApiUnreachableCode, $"API is unreachable: {exception.Message}", NoDetails);
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
            {
                return new SendAlertResultDto((int)response.StatusCode);
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return ToError(response.StatusCode, body);
        }
    }

    private static ErrorDto ToError(System.Net.HttpStatusCode statusCode, string body)
    {
        var unexpected = new ErrorDto(
            TestingErrors.UnexpectedStatusCode,
            $"API returned {(int)statusCode} ({statusCode}).",
            NoDetails);

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("code", out var code)
                || code.ValueKind != JsonValueKind.String)
            {
                return unexpected;
            }

            var message = ReadString(root, "detail") ?? ReadString(root, "title") ?? unexpected.Message;

            return new ErrorDto(code.GetString()!, message, ReadDetails(root));
        }
        catch (JsonException)
        {
            return unexpected;
        }
    }

    private static string? ReadString(JsonElement root, string propertyName) =>
        root.TryGetProperty(propertyName, out var element) && element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : null;

    private static Dictionary<string, string[]> ReadDetails(JsonElement root)
    {
        var details = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (!root.TryGetProperty("errors", out var errors) || errors.ValueKind != JsonValueKind.Object)
        {
            return details;
        }

        foreach (var property in errors.EnumerateObject())
        {
            if (property.Value.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            details[property.Name] = property.Value
                .EnumerateArray()
                .Where(message => message.ValueKind == JsonValueKind.String)
                .Select(message => message.GetString()!)
                .ToArray();
        }

        return details;
    }
}
