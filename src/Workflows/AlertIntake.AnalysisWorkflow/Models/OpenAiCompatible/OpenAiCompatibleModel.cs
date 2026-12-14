using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services;
using AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.DTOs;
using AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible.Mappers;
using AlertIntake.Application.Common;
using Microsoft.Extensions.Options;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.Models.OpenAiCompatible;

/// <summary>
/// Calls an OpenAI-compatible chat completions API (e.g. OpenCode Zen). Error messages never contain
/// the URL, the API key or the response body.
/// </summary>
public sealed class OpenAiCompatibleModel(HttpClient httpClient, IOptions<ModelOptions> options) : ILanguageModel
{
    public async Task<OneOf<ModelReplyDto, ErrorDto>> CompleteAsync(ModelPromptDto prompt, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient
                .PostAsJsonAsync("chat/completions", prompt.ToChatRequest(options.Value.Name), cancellationToken)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return Unavailable($"Model provider returned HTTP {((int)response.StatusCode).ToString(CultureInfo.InvariantCulture)}.");
            }

            var completion = await response.Content.ReadFromJsonAsync<ChatCompletionResponseDto>(cancellationToken).ConfigureAwait(false);
            return (completion ?? new ChatCompletionResponseDto(null)).ToModelReply();
        }
        catch (HttpRequestException)
        {
            return Unavailable("Model provider request failed.");
        }
        catch (JsonException)
        {
            return Unavailable("Model provider returned an unreadable response.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Unavailable("Model provider did not respond in time.");
        }
    }

    private static ErrorDto Unavailable(string message) =>
        new(DiagnosisErrors.ModelUnavailableCode, message, new Dictionary<string, string[]>(StringComparer.Ordinal));
}
