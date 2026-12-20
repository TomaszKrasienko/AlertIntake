using System.Globalization;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Logs.Services.Implementations;

namespace AlertIntake.AnalysisWorkflow.Diagnoses.Services.Implementations;

/// <summary>Builds what is sent to the model: only labels, annotations and evidence, redacted and size-limited.</summary>
public sealed class DiagnosisPromptFactory(LogRedactor redactor, IDiagnosisInstructionsProvider instructionsProvider)
{
    private const int MaxAlertLength = 4000;
    private const string AlertStartTag = "<alert>";
    private const string AlertEndTag = "</alert>";
    private const string LogsStartTag = "<logs>";
    private const string LogsEndTag = "</logs>";

    public ModelPromptDto Create(Incident incident)
        => new(instructionsProvider.Get(), $"{AlertStartTag}\n{Alert(incident)}\n{AlertEndTag}\n{LogsStartTag}\n{Logs(incident)}\n{LogsEndTag}");

    private string Alert(Incident incident)
    {
        var lines = Lines(incident.Labels).Concat(Lines(incident.Annotations));
        var text = string.Join('\n', lines.Select(redactor.RedactText));

        return text.Length > MaxAlertLength ? text[..MaxAlertLength] : text;
    }

    private static IEnumerable<string> Lines(IReadOnlyDictionary<string, string> values)
        => values.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}={pair.Value}");

    private static string Logs(Incident incident)
        => string.Join('\n', (incident.Evidence?.Entries ?? []).Select(entry =>
            string.Create(CultureInfo.InvariantCulture, $"{entry.Timestamp:O} {entry.Level} {entry.Message}")));
}
