using System.Net.Http.Json;
using System.Text.Json;
using AlertIntake.Ui.Alerts.DTOs;
using AlertIntake.Ui.Common;
using AlertIntake.Ui.Common.DTOs;
using AlertIntake.Ui.Common.Mappers;
using OneOf;

namespace AlertIntake.Ui.Alerts.Services.Implementations;

public sealed class AlertClient(HttpClient httpClient) : IAlertClient
{
    private const string Endpoint = "alerts";

    private static readonly IReadOnlyDictionary<string, string[]> NoDetails =
        new Dictionary<string, string[]>(StringComparer.Ordinal);

    public async Task<OneOf<IReadOnlyList<AlertDto>, ErrorDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var outcome = await GetAsync<AlertDto[]>(Endpoint, cancellationToken).ConfigureAwait(false);

        if (outcome.TryPickT1(out var error, out var alerts))
        {
            return error;
        }

        return OneOf<IReadOnlyList<AlertDto>, ErrorDto>.FromT0(alerts);
    }

    public Task<OneOf<AlertDetailsDto, ErrorDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        GetAsync<AlertDetailsDto>($"{Endpoint}/{id}", cancellationToken);

    private async Task<OneOf<TResponse, ErrorDto>> GetAsync<TResponse>(string uri, CancellationToken cancellationToken)
        where TResponse : class
    {
        try
        {
            using var response = await httpClient.GetAsync(uri, cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var problem = await response.Content
                    .ReadFromJsonAsync<ProblemResponseDto>(cancellationToken)
                    .ConfigureAwait(false);
                return problem.ToErrorDto(response.StatusCode, AlertErrors.UnexpectedResponseCode);
            }

            var body = await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken).ConfigureAwait(false);
            if (body is null)
            {
                return new ErrorDto(AlertErrors.UnexpectedResponseCode, "API returned an empty response.", NoDetails);
            }

            return body;
        }
        catch (HttpRequestException exception)
        {
            return new ErrorDto(AlertErrors.ApiUnreachableCode, $"API is unreachable: {exception.Message}", NoDetails);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new ErrorDto(AlertErrors.ApiUnreachableCode, "API did not answer in time.", NoDetails);
        }
        catch (JsonException)
        {
            return new ErrorDto(AlertErrors.UnexpectedResponseCode, "API returned an unreadable response.", NoDetails);
        }
    }
}
