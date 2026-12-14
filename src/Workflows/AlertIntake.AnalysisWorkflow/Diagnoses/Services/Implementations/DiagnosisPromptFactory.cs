using System.Globalization;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Logs.Services.Implementations;

namespace AlertIntake.AnalysisWorkflow.Diagnoses.Services.Implementations;

/// <summary>Builds what is sent to the model: only labels, annotations and evidence, redacted and size-limited.</summary>
public sealed class DiagnosisPromptFactory(LogRedactor redactor, IDiagnosisInstructionsProvider instructionsProvider)
{
    private const int MaxAlertLength = 4000;

    public ModelPromptDto Create(Incident incident) =>
        new(instructionsProvider.Get(), $"<alert>\n{Alert(incident)}\n</alert>\n<logs>\n{Logs(incident)}\n</logs>");

    private string Alert(Incident incident)
    {
        var lines = Lines(incident.Labels).Concat(Lines(incident.Annotations));
        var text = string.Join('\n', lines.Select(redactor.RedactText));

        return text.Length > MaxAlertLength ? text[..MaxAlertLength] : text;
    }

    private static IEnumerable<string> Lines(IReadOnlyDictionary<string, string> values) =>
        values.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}={pair.Value}");

    private static string Logs(Incident incident) =>
        string.Join('\n', (incident.Evidence?.Entries ?? []).Select(entry =>
            string.Create(CultureInfo.InvariantCulture, $"{entry.Timestamp:O} {entry.Level} {entry.Message}")));
}
