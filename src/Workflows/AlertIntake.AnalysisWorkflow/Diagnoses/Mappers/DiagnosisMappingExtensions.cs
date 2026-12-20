using System.Text.Json;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.AnalysisWorkflow.Diagnoses.Enums;
using AlertIntake.Application.Common;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.Diagnoses.Mappers;

public static class DiagnosisMappingExtensions
{
    private const int MaxCauseLength = 2000;
    private const string UnreadableAnswerMessage = "The model answer was unreadable.";

    /// <summary>Strict: the model answer is untrusted and may only set the cause text and a known outcome.</summary>
    public static OneOf<DiagnosisDto, ErrorDto> ToDiagnosis(this ModelReplyDto reply)
    {
        var answer = ReadAnswer(reply.Text);
        var cause = answer?.Cause?.Trim();
        var outcome = ToOutcome(answer?.Outcome);
        if (outcome is null || string.IsNullOrEmpty(cause))
        {
            return new ErrorDto(DiagnosisErrors.UnreadableAnswerCode, "The model answer was unreadable.",
                new Dictionary<string, string[]>(StringComparer.Ordinal));
        }

        return new DiagnosisDto(outcome.Value, cause.Length > MaxCauseLength ? cause[..MaxCauseLength] : cause);
    }

    private static DiagnosisAnswerDto? ReadAnswer(string text)
    {
        var start = text.IndexOf('{', StringComparison.Ordinal);
        var end = text.LastIndexOf('}');
        if (start < 0 || end < start)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<DiagnosisAnswerDto>(text[start..(end + 1)], JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static DiagnosisOutcome? ToOutcome(string? name)
    {
        foreach (var outcome in Enum.GetValues<DiagnosisOutcome>())
        {
            if (string.Equals(outcome.ToString(), name, StringComparison.OrdinalIgnoreCase))
            {
                return outcome;
            }
        }

        return null;
    }
}
