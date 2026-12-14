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
    public async Task GivenModelAnswer_WhenDiagnose_ThenSavesStatusAndCause(string outcome, IncidentStatus expected)
    {
        // Arrange
        var incident = Store(WithLogs());
        ModelAnswers(outcome, "Database pool exhausted.");

        // Act
        var result = await _sut.DiagnoseAsync(incident.Id, CancellationToken.None);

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
        var incident = Store(WithLogs());
        ModelAnswers("NeedsHuman", "The logs say too little.");

        // Act
        var result = await _sut.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        var saved = result.AsT0;
        saved.Status.ShouldBe(IncidentStatus.NeedsHuman);
        saved.Diagnosis.ShouldBe("The logs say too little.");
        saved.NeedsHumanReason.ShouldBe("The model could not determine the cause.");
    }

    [Fact]
    public async Task GivenNoLogsFound_WhenDiagnose_ThenNeedsHumanAndModelNotCalled()
    {
        // Arrange
        var incident = Store(CreateIncident().WithEvidence(LogEvidence.NoLogsFound(Now)));

        // Act
        var result = await _sut.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("No logs were found for the alert.");
        await _languageModel.DidNotReceive().CompleteAsync(Arg.Any<ModelPromptDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenNotCollectableLogs_WhenDiagnose_ThenNeedsHumanAndModelNotCalled()
    {
        // Arrange
        var incident = Store(CreateIncident().WithEvidence(LogEvidence.NotCollectable("Label 'service' is missing.", Now)));

        // Act
        var result = await _sut.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("Logs could not be collected: Label 'service' is missing.");
        await _languageModel.DidNotReceive().CompleteAsync(Arg.Any<ModelPromptDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenNeedsHumanIncident_WhenDiagnose_ThenUnchangedAndModelNotCalled()
    {
        // Arrange
        var incident = Store(CreateIncident().MarkNeedsHuman("Log provider is unavailable."));

        // Act
        var result = await _sut.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.ShouldBeSameAs(incident);
        _repository.DidNotReceive().TryReplace(Arg.Any<Incident>(), Arg.Any<Incident>());
        await _languageModel.DidNotReceive().CompleteAsync(Arg.Any<ModelPromptDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenAlreadyDiagnosed_WhenDiagnose_ThenModelNotCalled()
    {
        // Arrange
        var incident = Store(WithLogs().WithDiagnosis("Known.").MarkDiagnosed());

        // Act
        var result = await _sut.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.ShouldBeSameAs(incident);
        await _languageModel.DidNotReceive().CompleteAsync(Arg.Any<ModelPromptDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenModelError_WhenDiagnose_ThenNeedsHumanWithReasonAndOneCall()
    {
        // Arrange
        var incident = Store(WithLogs());
        ModelReturns(Error(DiagnosisErrors.ModelUnavailableCode, "Model provider returned HTTP 503."));

        // Act
        var result = await _sut.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("Model provider returned HTTP 503.");
        await _languageModel.Received(1).CompleteAsync(Arg.Any<ModelPromptDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenUnreadableAnswer_WhenDiagnose_ThenNeedsHumanWithReason()
    {
        // Arrange
        var incident = Store(WithLogs());
        ModelReturns(new ModelReplyDto("The database is down."));

        // Act
        var result = await _sut.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("The model answer was unreadable.");
        result.AsT0.Diagnosis.ShouldBeNull();
    }

    [Fact]
    public async Task GivenUnknownIncident_WhenDiagnose_ThenNotFoundError()
    {
        // Act
        var result = await _sut.DiagnoseAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(IncidentErrors.NotFoundCode);
    }

    [Fact]
    public async Task GivenChangedIncident_WhenDiagnose_ThenConcurrentUpdateError()
    {
        // Arrange
        var incident = Store(WithLogs());
        ModelAnswers("Diagnosed", "cause");
        _repository.TryReplace(Arg.Any<Incident>(), Arg.Any<Incident>()).Returns(false);

        // Act
        var result = await _sut.DiagnoseAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(IncidentErrors.ConcurrentUpdateCode);
    }

    #region Arrange

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private readonly IIncidentRepository _repository = Substitute.For<IIncidentRepository>();
    private readonly ILanguageModel _languageModel = Substitute.For<ILanguageModel>();
    private readonly DiagnosisService _sut;

    public DiagnosisServiceTests()
    {
        _repository.TryReplace(Arg.Any<Incident>(), Arg.Any<Incident>()).Returns(true);
        var promptFactory = new DiagnosisPromptFactory(new LogRedactor(), Substitute.For<IDiagnosisInstructionsProvider>());
        _sut = new DiagnosisService(_repository, promptFactory, _languageModel);
    }

    private static Incident CreateIncident() =>
        Incident.Create("fp", new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal), Now, null, Now);

    private static Incident WithLogs() =>
        CreateIncident().WithEvidence(
            LogEvidence.Collected([new EvidenceEntry(Now, "Error", "Database timeout")], truncated: false, Now));

    private Incident Store(Incident incident)
    {
        _repository.GetById(incident.Id).Returns(incident);
        return incident;
    }

    private void ModelAnswers(string outcome, string cause) =>
        ModelReturns(new ModelReplyDto(JsonSerializer.Serialize(new Answer(outcome, cause), JsonSerializerOptions.Web)));

    private void ModelReturns(OneOf<ModelReplyDto, ErrorDto> reply) =>
        _languageModel.CompleteAsync(Arg.Any<ModelPromptDto>(), Arg.Any<CancellationToken>()).Returns(reply);

    private static ErrorDto Error(string code, string message) =>
        new(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal));

    private sealed record Answer(string Outcome, string Cause);

    #endregion
}
