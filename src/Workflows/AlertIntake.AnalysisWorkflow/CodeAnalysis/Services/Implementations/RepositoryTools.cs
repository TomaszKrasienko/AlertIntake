using AlertIntake.Application.Common;
using Microsoft.Extensions.AI;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;

/// <summary>
/// The only tools of the code analysis agent: list, search and read. Every call and every returned byte counts
/// against the budget.
/// </summary>
public sealed class RepositoryTools
{
    private const string ListToolName = "list_files";
    private const string SearchToolName = "search_files";
    private const string ReadToolName = "read_file";

    public IList<AITool> Create(RepositoryReader reader, ToolBudget budget)
        =>
        [
            AIFunctionFactory.Create(
                (string directory) => Run(budget, () => ToText(reader.List(directory))), ListToolName),
            AIFunctionFactory.Create(
                (string text) => Run(budget, () => ToText(reader.Search(text))), SearchToolName),
            AIFunctionFactory.Create(
                (string path, int startLine, int lineCount)
                    => Run(budget, () => ToText(reader.Read(path, startLine, lineCount))),
                ReadToolName)
        ];

    private static string Run(ToolBudget budget, Func<string> tool)
    {
        if (!budget.TryUseCall())
        {
            return CodeAnalysisErrors.LimitReachedMessage;
        }

        var output = tool();
        return budget.TryConsume(output) ? output : CodeAnalysisErrors.LimitReachedMessage;
    }

    private static string ToText(OneOf<IReadOnlyList<string>, ErrorDto> outcome)
        => outcome.TryPickT1(out var error, out var lines) ? error.Message : string.Join('\n', lines);

    private static string ToText(OneOf<string, ErrorDto> outcome)
        => outcome.TryPickT1(out var error, out var content) ? error.Message : content;
}
