using System.Net;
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

            var problem = await ReadProblemAsync(response, cancellationToken).ConfigureAwait(false);
            return ToError(response.StatusCode, problem);
        }
    }

    private static async Task<ProblemResponseDto?> ReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemResponseDto>(cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ErrorDto ToError(HttpStatusCode statusCode, ProblemResponseDto? problem)
    {
        var unexpectedMessage = $"API returned {(int)statusCode} ({statusCode}).";

        if (string.IsNullOrEmpty(problem?.Code))
        {
            return new ErrorDto(TestingErrors.UnexpectedStatusCode, unexpectedMessage, NoDetails);
        }

        return new ErrorDto(
            problem.Code,
            problem.Detail ?? problem.Title ?? unexpectedMessage,
            problem.Errors ?? NoDetails);
    }
}
