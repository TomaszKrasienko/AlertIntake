using AlertIntake.AnalysisWorkflow.CodeAnalysis.Mappers;
using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.SourceCode.Services;
using Microsoft.Extensions.Options;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;

/// <summary>
/// Analyzes the code of the service for an incident that needs it. Nothing is retried; every expected failure
/// ends as an incident that needs a human, with the first diagnosis unchanged.
/// </summary>
public sealed class CodeAnalysisService(
    IIncidentRepository repository,
    ISourceCodeFetcher sourceCodeFetcher,
    ICodeAnalysisAgent codeAnalysisAgent,
    CodeAnalysisPromptFactory promptFactory,
    IOptions<CodeAnalysisOptions> options) : ICodeAnalysisService
{
    private const string ServiceLabel = "service";
    private const string ServiceLabelMissingReason = $"Label '{ServiceLabel}' is missing.";
    private const string TimeoutReason = "The code analysis did not finish in time.";
    private const string CauseNotFoundReason = "The model did not find the cause in the code.";

    public async Task<OneOf<Incident, ErrorDto>> AnalyzeAsync(Guid incidentId, CancellationToken cancellationToken)
    {
        var incident = repository.GetById(incidentId);
        if (incident is null)
        {
            return new ErrorDto(IncidentErrors.NotFoundCode, IncidentErrors.NotFoundMessage,
                new Dictionary<string, string[]>(StringComparer.Ordinal));
        }

        if (incident.Status != IncidentStatus.NeedsSourceCode)
        {
            return incident;
        }

        if (!incident.Labels.TryGetValue(ServiceLabel, out var service) || string.IsNullOrWhiteSpace(service))
        {
            return Save(incident, incident.MarkNeedsHuman(ServiceLabelMissingReason));
        }

        var fetched = await sourceCodeFetcher.FetchAsync(service, cancellationToken).ConfigureAwait(false);
        if (fetched.TryPickT1(out var fetchError, out var checkout))
        {
            return Save(incident, incident.MarkNeedsHuman(fetchError.Message));
        }

        await using (checkout.ConfigureAwait(false))
        {
            var analyzed = await AnalyzeCodeAsync(incident, new RepositoryReader(checkout.RootPath), cancellationToken)
                .ConfigureAwait(false);
            return Save(incident, analyzed);
        }
    }

    private async Task<Incident> AnalyzeCodeAsync(
        Incident incident,
        RepositoryReader reader,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.Timeout);
        try
        {
            var completion = await codeAnalysisAgent
                .RunAsync(promptFactory.Create(incident), reader, timeout.Token)
                .ConfigureAwait(false);
            if (completion.TryPickT1(out var agentError, out var reply))
            {
                return incident.MarkNeedsHuman(agentError.Message);
            }

            if (reply.ToCodeAnalysis(reader).TryPickT1(out var unreadable, out var codeAnalysis))
            {
                return incident.MarkNeedsHuman(unreadable.Message);
            }

            return codeAnalysis is null
                ? incident.MarkNeedsHuman(CauseNotFoundReason)
                : incident.MarkNeedsFix(codeAnalysis);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return incident.MarkNeedsHuman(TimeoutReason);
        }
    }

    private OneOf<Incident, ErrorDto> Save(Incident current, Incident updated)
    {
        if (!repository.TryReplace(current, updated))
        {
            return new ErrorDto(IncidentErrors.ConcurrentUpdateCode, IncidentErrors.ConcurrentUpdateMessage,
                new Dictionary<string, string[]>(StringComparer.Ordinal));
        }

        return updated;
    }
}
