using System.Globalization;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Logs.Services.Implementations;

namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;

/// <summary>Builds the first message of the code analysis: the alert, the diagnosis and the evidence, redacted and size-limited.</summary>
/// <remarks>TODO: repository content read by the agent is sent to the external model without redaction.</remarks>
public sealed class CodeAnalysisPromptFactory(LogRedactor redactor, ICodeAnalysisInstructionsProvider instructionsProvider)
{
    private const int MaxAlertLength = 4000;

    public ModelPromptDto Create(Incident incident)
        => new(
            instructionsProvider.Get(),
            string.Join('\n', Section("alert", Alert(incident)), Section("diagnosis", Diagnosis(incident)), Section("logs", Logs(incident))));

    private static string Section(string tag, string content)
        => $"<{tag}>\n{content}\n</{tag}>";

    private string Alert(Incident incident)
        => Cut(string.Join('\n', Lines(incident.Labels).Concat(Lines(incident.Annotations)).Select(redactor.RedactText)));

    private string Diagnosis(Incident incident)
        => Cut(redactor.RedactText(incident.Diagnosis ?? string.Empty));

    private static string Cut(string text)
        => text.Length > MaxAlertLength ? text[..MaxAlertLength] : text;

    private static IEnumerable<string> Lines(IReadOnlyDictionary<string, string> values)
        => values.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}={pair.Value}");

    private static string Logs(Incident incident)
        => string.Join('\n', (incident.Evidence?.Entries ?? []).Select(entry =>
            string.Create(CultureInfo.InvariantCulture, $"{entry.Timestamp:O} {entry.Level} {entry.Message}")));
}
