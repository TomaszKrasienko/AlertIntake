using System.Text.Json;
using AlertIntake.AnalysisWorkflow.Diagnoses;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services.Implementations;
using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Logs.Services.Implementations;
using NSubstitute;
using OneOf;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Diagnoses;

public sealed class DiagnosisServiceTests
{
    [Theory]
    [InlineData("Diagnosed", IncidentStatus.Diagnosed)]
    [InlineData("NeedsSourceCode", IncidentStatus.NeedsSourceCode)]
    public async Task GivenModelAnswer_WhenDiagnose_ThenSavesStatusAndCauseWithoutNeedsHumanReason(string outcome, IncidentStatus expected)
    {
        // Arrange
        var incident = StoreIncident(CreateIncidentWithLogs());
        ModelAnswers(outcome, "Database pool exhausted.");

        // Act
        var result = await _diagnosisService.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        var saved = result.AsT0;
        saved.Status.ShouldBe(expected);
        saved.Diagnosis.ShouldBe("Database pool exhausted.");
        saved.NeedsHumanReason.ShouldBeNull();
        _repository.Received(1).TryReplace(incident, saved);
    }

    [Fact]
    public async Task GivenModelNeedsHuman_WhenDiagnose_ThenNeedsHumanWithCauseAndReason()
    {
        // Arrange
        var incident = StoreIncident(CreateIncidentWithLogs());
        ModelAnswers("NeedsHuman", "The logs say too little.");

        // Act
        var result = await _diagnosisService.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        var saved = result.AsT0;
        saved.Status.ShouldBe(IncidentStatus.NeedsHuman);
        saved.Diagnosis.ShouldBe("The logs say too little.");
        saved.NeedsHumanReason.ShouldBe("The model could not determine the cause.");
    }

    [Fact]
    public async Task GivenUnknownIncident_WhenDiagnose_ThenReturnsNotFoundError()
    {
        // Act
        var result = await _diagnosisService.DiagnoseAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(IncidentErrors.NotFoundCode);
    }

    [Theory]
    [InlineData(IncidentStatus.NeedsHuman)]
    [InlineData(IncidentStatus.Diagnosed)]
    public async Task GivenIncidentThatIsNotOpen_WhenDiagnose_ThenUnchangedAndModelNotCalled(IncidentStatus status)
    {
        // Arrange
        var incident = StoreIncident(CreateIncidentWithStatus(status));

        // Act
        var result = await _diagnosisService.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.ShouldBeSameAs(incident);
        _repository.DidNotReceive().TryReplace(Arg.Any<Incident>(), Arg.Any<Incident>());
        await _languageModel.DidNotReceive().CompleteAsync(Arg.Any<ModelPromptDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenNoLogsFound_WhenDiagnose_ThenReturnsNeedsHumanWithReasonAndDoesNotCallModel()
    {
        // Arrange
        var incident = StoreIncident(CreateIncident().WithEvidence(LogEvidence.NoLogsFound(Now)));

        // Act
        var result = await _diagnosisService.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("No logs were found for the alert.");
        await _languageModel.DidNotReceive().CompleteAsync(Arg.Any<ModelPromptDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenNotCollectableLogs_WhenDiagnose_ThenReturnsNeedsHumanWithReasonAndDoesNotCallModel()
    {
        // Arrange
        var incident = StoreIncident(CreateIncident().WithEvidence(LogEvidence.NotCollectable("Label 'service' is missing.", Now)));

        // Act
        var result = await _diagnosisService.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("Logs could not be collected: Label 'service' is missing.");
        await _languageModel.DidNotReceive().CompleteAsync(Arg.Any<ModelPromptDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenModelError_WhenDiagnose_ThenNeedsHumanWithReasonAndOneCall()
    {
        // Arrange
        var incident = StoreIncident(CreateIncidentWithLogs());
        ModelReturns(CreateError(DiagnosisErrors.ModelUnavailableCode, "Model provider returned HTTP 503."));

        // Act
        var result = await _diagnosisService.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("Model provider returned HTTP 503.");
        await _languageModel.Received(1).CompleteAsync(Arg.Any<ModelPromptDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenUnreadableAnswer_WhenDiagnose_ThenReturnsNeedsHumanWithReasonAndNoDiagnosis()
    {
        // Arrange
        var incident = StoreIncident(CreateIncidentWithLogs());
        ModelReturns(new ModelReplyDto("The database is down."));

        // Act
        var result = await _diagnosisService.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("The model answer was unreadable.");
        result.AsT0.Diagnosis.ShouldBeNull();
    }

    [Fact]
    public async Task GivenChangedIncident_WhenDiagnose_ThenReturnsConcurrentUpdateError()
    {
        // Arrange
        var incident = StoreIncident(CreateIncidentWithLogs());
        ModelAnswers("Diagnosed", "cause");
        _repository.TryReplace(Arg.Any<Incident>(), Arg.Any<Incident>()).Returns(false);

        // Act
        var result = await _diagnosisService.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(IncidentErrors.ConcurrentUpdateCode);
    }

    #region Arrange

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private readonly IIncidentRepository _repository = Substitute.For<IIncidentRepository>();
    private readonly ILanguageModel _languageModel = Substitute.For<ILanguageModel>();
    private readonly DiagnosisService _diagnosisService;

    public DiagnosisServiceTests()
    {
        _repository.TryReplace(Arg.Any<Incident>(), Arg.Any<Incident>()).Returns(true);
        var promptFactory = new DiagnosisPromptFactory(new LogRedactor(), Substitute.For<IDiagnosisInstructionsProvider>());
        _diagnosisService = new DiagnosisService(_repository, promptFactory, _languageModel);
    }

    private static Incident CreateIncident()
        => Incident.Create("fp", new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal), Now, null, Now);

    private static Incident CreateIncidentWithStatus(IncidentStatus status)
        => status switch
        {
            IncidentStatus.NeedsHuman => CreateIncident().MarkNeedsHuman("Log provider is unavailable."),
            IncidentStatus.Diagnosed => CreateIncidentWithLogs().WithDiagnosis("Known.").MarkDiagnosed(),
            _ => throw new ArgumentOutOfRangeException(nameof(status)),
        };

    private static Incident CreateIncidentWithLogs()
        => CreateIncident().WithEvidence(
            LogEvidence.Collected([new EvidenceEntry(Now, "Error", "Database timeout")], truncated: false, Now));

    private Incident StoreIncident(Incident incident)
    {
        _repository.GetById(incident.Id).Returns(incident);
        return incident;
    }

    private void ModelAnswers(string outcome, string cause)
        => ModelReturns(new ModelReplyDto(JsonSerializer.Serialize(new Answer(outcome, cause), JsonSerializerOptions.Web)));

    private void ModelReturns(OneOf<ModelReplyDto, ErrorDto> reply)
        => _languageModel.CompleteAsync(Arg.Any<ModelPromptDto>(), Arg.Any<CancellationToken>()).Returns(reply);

    private static ErrorDto CreateError(string code, string message)
        => new(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal));

    private sealed record Answer(string Outcome, string Cause);

    #endregion
}
