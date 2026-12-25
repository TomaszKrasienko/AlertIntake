using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services;
using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.Application.Common;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;

/// <summary>
/// A <see cref="ChatClientAgent"/> limited to the repository tools. An exhausted budget fails the run whatever the
/// model answered. Error messages never contain the exception of the client.
/// </summary>
public sealed class CodeAnalysisAgent(
    IChatClient chatClient,
    RepositoryTools repositoryTools,
    IOptions<CodeAnalysisOptions> options) : ICodeAnalysisAgent
{
    private const string AgentName = "code-analysis";
    private const string AgentDescription = "Finds the cause of an alert in the code.";
    private const string RequestFailedMessage = "Model provider request failed during the code analysis.";

    public async Task<OneOf<ModelReplyDto, ErrorDto>> RunAsync(
        ModelPromptDto prompt,
        RepositoryReader reader,
        CancellationToken cancellationToken)
    {
        var limits = options.Value;
        var budget = new ToolBudget(limits.MaxToolCalls, limits.MaxReadBytes);
        var client = chatClient.AsBuilder()
            .UseFunctionInvocation(configure: invoking
                => invoking.MaximumIterationsPerRequest = limits.MaxToolCalls + 1)
            .Build();
        var agent = new ChatClientAgent(
            client, prompt.Instructions, AgentName, AgentDescription, repositoryTools.Create(reader, budget));

        try
        {
            var response = await agent.RunAsync(prompt.Input, cancellationToken: cancellationToken).ConfigureAwait(false);
            return budget.Exhausted
                ? Error(CodeAnalysisErrors.LimitReachedCode, CodeAnalysisErrors.LimitReachedMessage)
                : new ModelReplyDto(response.Text);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return Error(DiagnosisErrors.ModelUnavailableCode, RequestFailedMessage);
        }
    }

    private static ErrorDto Error(string code, string message)
        => new(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal));
}
