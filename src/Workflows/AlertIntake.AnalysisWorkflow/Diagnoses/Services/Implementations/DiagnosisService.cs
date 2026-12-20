using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.AnalysisWorkflow.Diagnoses.Enums;
using AlertIntake.AnalysisWorkflow.Diagnoses.Mappers;
using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Incidents.Enums;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.Diagnoses.Services.Implementations;

public sealed class DiagnosisService(
    IIncidentRepository repository,
    DiagnosisPromptFactory promptFactory,
    ILanguageModel languageModel) : IDiagnosisService
{
    private const string NoLogsFoundReason = "No logs were found for the alert.";
    private const string NotCollectableReasonPrefix = "Logs could not be collected: ";
    private const string NoLogsCollectedReason = "No logs were collected for the alert.";
    private const string CauseUnknownReason = "The model could not determine the cause.";

    public async Task<OneOf<Incident, ErrorDto>> DiagnoseAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        var incident = repository.GetById(incidentId);
        if (incident is null)
        {
            return Error(IncidentErrors.NotFoundCode, IncidentErrors.NotFoundMessage);
        }

        if (incident.Status != IncidentStatus.Open)
        {
            return incident;
        }

        if (incident.Evidence is not { Status: EvidenceStatus.Collected })
        {
            return Save(incident, incident.MarkNeedsHuman(MissingLogsReason(incident.Evidence)));
        }

        var completion = await languageModel.CompleteAsync(promptFactory.Create(incident), cancellationToken).ConfigureAwait(false);
        if (completion.TryPickT1(out var modelError, out var reply))
        {
            return Save(incident, incident.MarkNeedsHuman(modelError.Message));
        }

        if (reply.ToDiagnosis().TryPickT1(out var unreadable, out var diagnosis))
        {
            return Save(incident, incident.MarkNeedsHuman(unreadable.Message));
        }

        return Save(incident, Apply(incident, diagnosis));
    }

    private static string MissingLogsReason(LogEvidence? evidence)
        => evidence?.Status switch
        {
            EvidenceStatus.NoLogsFound => NoLogsFoundReason,
            EvidenceStatus.NotCollectable => $"{NotCollectableReasonPrefix}{evidence.Reason}",
            _ => NoLogsCollectedReason
        };

    private static Incident Apply(Incident incident, DiagnosisDto diagnosis)
    {
        var diagnosed = incident.WithDiagnosis(diagnosis.Cause);
        return diagnosis.Outcome switch
        {
            DiagnosisOutcome.Diagnosed => diagnosed.MarkDiagnosed(),
            DiagnosisOutcome.NeedsSourceCode => diagnosed.MarkNeedsSourceCode(),
            _ => diagnosed.MarkNeedsHuman(CauseUnknownReason)
        };
    }

    private OneOf<Incident, ErrorDto> Save(Incident current, Incident updated)
    {
        if (!repository.TryReplace(current, updated))
        {
            return Error(IncidentErrors.ConcurrentUpdateCode, IncidentErrors.ConcurrentUpdateMessage);
        }

        return updated;
    }

    private static ErrorDto Error(string code, string message)
        => new(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal));
}
