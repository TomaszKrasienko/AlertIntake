using System.Text.Json;
using AlertIntake.AnalysisWorkflow.CodeAnalysis;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.DTOs;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Logs.Services.Implementations;
using AlertIntake.Application.SourceCode;
using AlertIntake.Application.SourceCode.Services;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using OneOf;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.CodeAnalysis;

public sealed class CodeAnalysisServiceTests : IDisposable
{
    [Fact]
    public async Task GivenCauseFound_WhenAnalyze_ThenSavesNeedsFixWithCodeAnalysisAndReleasesCheckout()
    {
        // Arrange
        var incident = StoreIncident(CreateNeedsSourceCodeIncident());
        AgentAnswers("Found", "Null order", new CodeLocationAnswerDto(ExistingFile, 1, 1));

        // Act
        var result = await _codeAnalysisService.AnalyzeAsync(incident.Id, CancellationToken.None);

        // Assert
        var saved = result.AsT0;
        saved.Status.ShouldBe(IncidentStatus.NeedsFix);
        saved.CodeAnalysis.ShouldNotBeNull().Description.ShouldBe("Null order");
        _repository.Received(1).TryReplace(incident, saved);
        _releases.ShouldBe(1);
    }

    [Theory]
    [InlineData(IncidentStatus.Open)]
    [InlineData(IncidentStatus.Diagnosed)]
    [InlineData(IncidentStatus.NeedsHuman)]
    public async Task GivenOtherStatus_WhenAnalyze_ThenDoesNotFetch(IncidentStatus status)
    {
        // Arrange
        var incident = StoreIncident(CreateIncidentWithStatus(status));

        // Act
        await _codeAnalysisService.AnalyzeAsync(incident.Id, CancellationToken.None);

        // Assert
        await _sourceCodeFetcher.DidNotReceive().FetchAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenUnknownIncident_WhenAnalyze_ThenReturnsNotFoundError()
    {
        // Act
        var result = await _codeAnalysisService.AnalyzeAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(IncidentErrors.NotFoundCode);
    }

    [Fact]
    public async Task GivenNoServiceLabel_WhenAnalyze_ThenReturnsNeedsHumanWithReason()
    {
        // Arrange
        var incident = StoreIncident(CreateIncident(new Dictionary<string, string>(StringComparer.Ordinal)).MarkNeedsSourceCode());

        // Act
        var result = await _codeAnalysisService.AnalyzeAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("Label 'service' is missing.");
    }

    [Fact]
    public async Task GivenFetchError_WhenAnalyze_ThenReturnsNeedsHumanWithReasonAndKeepsDiagnosis()
    {
        // Arrange
        var incident = StoreIncident(CreateNeedsSourceCodeIncident());
        _sourceCodeFetcher.FetchAsync(Service, Arg.Any<CancellationToken>())
            .Returns(CreateError(SourceCodeErrors.FetchFailedCode, "Source code could not be fetched."));

        // Act
        var result = await _codeAnalysisService.AnalyzeAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("Source code could not be fetched.");
        result.AsT0.Diagnosis.ShouldBe(Diagnosis);
    }

    [Fact]
    public async Task GivenAgentError_WhenAnalyze_ThenReturnsNeedsHumanWithReason()
    {
        // Arrange
        var incident = StoreIncident(CreateNeedsSourceCodeIncident());
        AgentReturns(CreateError(CodeAnalysisErrors.LimitReachedCode, "Limit reached."));

        // Act
        var result = await _codeAnalysisService.AnalyzeAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("Limit reached.");
    }

    [Fact]
    public async Task GivenTimeout_WhenAnalyze_ThenReturnsNeedsHumanWithReason()
    {
        // Arrange
        var incident = StoreIncident(CreateNeedsSourceCodeIncident());
        _codeAnalysisAgent.RunAsync(Arg.Any<ModelPromptDto>(), Arg.Any<RepositoryReader>(), Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                await Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>()).ConfigureAwait(false);
                return OneOf<ModelReplyDto, ErrorDto>.FromT0(new ModelReplyDto(string.Empty));
            });
        var codeAnalysisService = CreateCodeAnalysisService(TimeSpan.FromMilliseconds(50));

        // Act
        var result = await codeAnalysisService.AnalyzeAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("The code analysis did not finish in time.");
    }

    [Fact]
    public async Task GivenUnreadableAnswer_WhenAnalyze_ThenReturnsNeedsHumanWithReason()
    {
        // Arrange
        var incident = StoreIncident(CreateNeedsSourceCodeIncident());
        AgentReturns(new ModelReplyDto("The order is null."));

        // Act
        var result = await _codeAnalysisService.AnalyzeAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe(CodeAnalysisErrors.UnreadableAnswerMessage);
    }

    [Fact]
    public async Task GivenCauseNotFound_WhenAnalyze_ThenReturnsNeedsHumanWithReason()
    {
        // Arrange
        var incident = StoreIncident(CreateNeedsSourceCodeIncident());
        AgentAnswers("NotFound", description: null);

        // Act
        var result = await _codeAnalysisService.AnalyzeAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("The model did not find the cause in the code.");
    }

    [Fact]
    public async Task GivenAgentThrows_WhenAnalyze_ThenReleasesCheckout()
    {
        // Arrange
        var incident = StoreIncident(CreateNeedsSourceCodeIncident());
        _codeAnalysisAgent.RunAsync(Arg.Any<ModelPromptDto>(), Arg.Any<RepositoryReader>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        // Act
        await Record.ExceptionAsync(() => _codeAnalysisService.AnalyzeAsync(incident.Id, CancellationToken.None));

        // Assert
        _releases.ShouldBe(1);
    }

    [Fact]
    public async Task GivenChangedIncident_WhenAnalyze_ThenReturnsConcurrentUpdateError()
    {
        // Arrange
        var incident = StoreIncident(CreateNeedsSourceCodeIncident());
        AgentAnswers("NotFound", description: null);
        _repository.TryReplace(Arg.Any<Incident>(), Arg.Any<Incident>()).Returns(false);

        // Act
        var result = await _codeAnalysisService.AnalyzeAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(IncidentErrors.ConcurrentUpdateCode);
    }

    #region Arrange

    private const string Service = "orders";
    private const string ExistingFile = "Orders.cs";
    private const string Diagnosis = "Null reference in order handler.";

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private readonly DirectoryInfo _temporaryDirectory = Directory.CreateTempSubdirectory("alert-intake-analysis-");
    private readonly IIncidentRepository _repository = Substitute.For<IIncidentRepository>();
    private readonly ISourceCodeFetcher _sourceCodeFetcher = Substitute.For<ISourceCodeFetcher>();
    private readonly ICodeAnalysisAgent _codeAnalysisAgent = Substitute.For<ICodeAnalysisAgent>();
    private readonly CodeAnalysisService _codeAnalysisService;
    private int _releases;

    public CodeAnalysisServiceTests()
    {
        File.WriteAllText(Path.Combine(_temporaryDirectory.FullName, ExistingFile), "public sealed class Orders;");
        _repository.TryReplace(Arg.Any<Incident>(), Arg.Any<Incident>()).Returns(true);
        _sourceCodeFetcher.FetchAsync(Service, Arg.Any<CancellationToken>()).Returns(new SourceCheckout(
            _temporaryDirectory.FullName,
            () =>
            {
                _releases++;
                return ValueTask.CompletedTask;
            }));
        _codeAnalysisService = CreateCodeAnalysisService(TimeSpan.FromMinutes(1));
    }

    private CodeAnalysisService CreateCodeAnalysisService(TimeSpan timeout)
        => new(
            _repository,
            _sourceCodeFetcher,
            _codeAnalysisAgent,
            new CodeAnalysisPromptFactory(new LogRedactor(), Substitute.For<ICodeAnalysisInstructionsProvider>()),
            Options.Create(new CodeAnalysisOptions { InstructionsPath = "unused.md", Timeout = timeout }));

    private static Incident CreateIncident(Dictionary<string, string> labels)
        => Incident.Create("fp", labels, new Dictionary<string, string>(StringComparer.Ordinal), Now, null, Now);

    private static Incident CreateNeedsSourceCodeIncident()
        => CreateIncident(new Dictionary<string, string>(StringComparer.Ordinal) { ["service"] = Service })
            .WithDiagnosis(Diagnosis)
            .MarkNeedsSourceCode();

    private static Incident CreateIncidentWithStatus(IncidentStatus status)
    {
        var incident = CreateIncident(new Dictionary<string, string>(StringComparer.Ordinal) { ["service"] = Service });
        return status switch
        {
            IncidentStatus.Diagnosed => incident.MarkDiagnosed(),
            IncidentStatus.NeedsHuman => incident.MarkNeedsHuman("No logs."),
            _ => incident,
        };
    }

    private Incident StoreIncident(Incident incident)
    {
        _repository.GetById(incident.Id).Returns(incident);
        return incident;
    }

    private void AgentAnswers(string outcome, string? description, params CodeLocationAnswerDto[] files)
        => AgentReturns(new ModelReplyDto(JsonSerializer.Serialize(
            new CodeAnalysisAnswerDto(outcome, description, files), JsonSerializerOptions.Web)));

    private void AgentReturns(OneOf<ModelReplyDto, ErrorDto> reply)
        => _codeAnalysisAgent.RunAsync(Arg.Any<ModelPromptDto>(), Arg.Any<RepositoryReader>(), Arg.Any<CancellationToken>())
            .Returns(reply);

    private static ErrorDto CreateError(string code, string message)
        => new(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal));

    public void Dispose()
        => _temporaryDirectory.Delete(recursive: true);

    #endregion
}
