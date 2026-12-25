using AlertIntake.AnalysisWorkflow.CodeAnalysis;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;
using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.CodeAnalysis;

public sealed class CodeAnalysisAgentTests : IDisposable
{
    [Fact]
    public async Task GivenTextAnswer_WhenRun_ThenReturnsReply()
    {
        // Arrange
        ModelResponds(CreateTextResponse("the answer"));
        var codeAnalysisAgent = CreateCodeAnalysisAgent(maxToolCalls: 5);

        // Act
        var result = await codeAnalysisAgent.RunAsync(_prompt, _repositoryReader, CancellationToken.None);

        // Assert
        result.AsT0.ShouldBe(new ModelReplyDto("the answer"));
    }

    [Fact]
    public async Task GivenToolCall_WhenRun_ThenSendsFileContentBackToModel()
    {
        // Arrange
        ModelResponds(CreateToolCallResponse(CreateReadFileCall("call-1")), CreateTextResponse("the answer"));
        var codeAnalysisAgent = CreateCodeAnalysisAgent(maxToolCalls: 5);

        // Act
        await codeAnalysisAgent.RunAsync(_prompt, _repositoryReader, CancellationToken.None);

        // Assert
        var toolResult = _requests[1].SelectMany(message => message.Contents).OfType<FunctionResultContent>().ShouldHaveSingleItem();
        toolResult.Result.ShouldNotBeNull().ToString().ShouldBe("1: public sealed class Orders;");
    }

    [Fact]
    public async Task GivenAnyRun_WhenRun_ThenOffersOnlyListSearchAndRead()
    {
        // Arrange
        ModelResponds(CreateTextResponse("the answer"));
        var codeAnalysisAgent = CreateCodeAnalysisAgent(maxToolCalls: 5);

        // Act
        await codeAnalysisAgent.RunAsync(_prompt, _repositoryReader, CancellationToken.None);

        // Assert
        _offeredTools.ShouldBe(["list_files", "search_files", "read_file"]);
    }

    [Fact]
    public async Task GivenCallLimitReached_WhenRun_ThenReturnsLimitError()
    {
        // Arrange
        ModelResponds(
            CreateToolCallResponse(CreateReadFileCall("call-1"), CreateReadFileCall("call-2")),
            CreateTextResponse("the answer"));
        var codeAnalysisAgent = CreateCodeAnalysisAgent(maxToolCalls: 1);

        // Act
        var result = await codeAnalysisAgent.RunAsync(_prompt, _repositoryReader, CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(CodeAnalysisErrors.LimitReachedCode);
    }

    [Fact]
    public async Task GivenClientThrows_WhenRun_ThenReturnsModelUnavailable()
    {
        // Arrange
        _chatClient.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("secret url"));
        var codeAnalysisAgent = CreateCodeAnalysisAgent(maxToolCalls: 5);

        // Act
        var result = await codeAnalysisAgent.RunAsync(_prompt, _repositoryReader, CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(DiagnosisErrors.ModelUnavailableCode);
    }

    #region Arrange

    private readonly DirectoryInfo _temporaryDirectory = Directory.CreateTempSubdirectory("alert-intake-agent-");
    private readonly IChatClient _chatClient = Substitute.For<IChatClient>();
    private readonly ModelPromptDto _prompt = new("analyze the code", "the alert");
    private readonly RepositoryReader _repositoryReader;
    private readonly List<IReadOnlyList<ChatMessage>> _requests = [];
    private IReadOnlyList<string> _offeredTools = [];

    public CodeAnalysisAgentTests()
    {
        File.WriteAllText(Path.Combine(_temporaryDirectory.FullName, "Orders.cs"), "public sealed class Orders;");
        _repositoryReader = new RepositoryReader(_temporaryDirectory.FullName);
    }

    private CodeAnalysisAgent CreateCodeAnalysisAgent(int maxToolCalls)
        => new(_chatClient, new RepositoryTools(), Options.Create(
            new CodeAnalysisOptions { InstructionsPath = "unused.md", MaxToolCalls = maxToolCalls }));

    private void ModelResponds(params ChatResponse[] responses)
    {
        var remaining = new Queue<ChatResponse>(responses);
        _chatClient.GetResponseAsync(Arg.Any<IEnumerable<ChatMessage>>(), Arg.Any<ChatOptions?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                _requests.Add(call.Arg<IEnumerable<ChatMessage>>().ToArray());
                _offeredTools = call.Arg<ChatOptions?>()?.Tools?.Select(tool => tool.Name).ToArray() ?? [];
                return Task.FromResult(remaining.Dequeue());
            });
    }

    private static ChatResponse CreateTextResponse(string text)
        => new(new ChatMessage(ChatRole.Assistant, text));

    private static ChatResponse CreateToolCallResponse(params FunctionCallContent[] calls)
        => new(new ChatMessage(ChatRole.Assistant, [.. calls]));

    private static FunctionCallContent CreateReadFileCall(string callId)
        => new(callId, "read_file", new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["path"] = "Orders.cs",
            ["startLine"] = 1,
            ["lineCount"] = 10
        });

    public void Dispose()
        => _temporaryDirectory.Delete(recursive: true);

    #endregion
}
