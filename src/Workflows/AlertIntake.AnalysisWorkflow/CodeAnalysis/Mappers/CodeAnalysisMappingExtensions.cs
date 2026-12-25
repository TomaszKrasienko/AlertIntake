using System.Text.Json;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.DTOs;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Enums;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.Mappers;

public static class CodeAnalysisMappingExtensions
{
    private const int MaxDescriptionLength = 4000;
    private const int MaxLocations = 20;

    /// <summary>
    /// Reads the answer of the model. <c>null</c> means that the model did not find the cause. Locations in files
    /// that are not in the repository are dropped.
    /// </summary>
    public static OneOf<CodeAnalysisResult?, ErrorDto> ToCodeAnalysis(this ModelReplyDto reply, RepositoryReader reader)
    {
        var answer = Deserialize(reply.Text);
        var outcome = Enum.GetValues<CodeAnalysisOutcome>()
            .Cast<CodeAnalysisOutcome?>()
            .FirstOrDefault(value => string.Equals(value.ToString(), answer?.Outcome, StringComparison.OrdinalIgnoreCase));
        if (outcome is null)
        {
            return Unreadable();
        }

        if (outcome == CodeAnalysisOutcome.NotFound)
        {
            return (CodeAnalysisResult?)null;
        }

        var description = answer!.Description?.Trim();
        var files = answer.Files ?? [];
        if (string.IsNullOrEmpty(description) || files.Any(file => !HasValidRange(file)))
        {
            return Unreadable();
        }

        var locations = files
            .Where(file => file!.Path is not null && reader.Contains(file.Path))
            .Take(MaxLocations)
            .Select(file => new CodeLocation(file!.Path!, file.StartLine, file.EndLine))
            .ToArray();
        if (locations.Length == 0)
        {
            return Unreadable();
        }

        return new CodeAnalysisResult(
            description.Length > MaxDescriptionLength ? description[..MaxDescriptionLength] : description,
            locations);
    }

    private static bool HasValidRange(CodeLocationAnswerDto? file)
        => file is { StartLine: >= 1 } && file.EndLine >= file.StartLine;

    private static CodeAnalysisAnswerDto? Deserialize(string text)
    {
        var start = text.IndexOf('{', StringComparison.Ordinal);
        var end = text.LastIndexOf('}');
        if (start < 0 || end < start)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<CodeAnalysisAnswerDto>(text[start..(end + 1)], JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ErrorDto Unreadable()
        => new(CodeAnalysisErrors.UnreadableAnswerCode, CodeAnalysisErrors.UnreadableAnswerMessage,
            new Dictionary<string, string[]>(StringComparer.Ordinal));
}
