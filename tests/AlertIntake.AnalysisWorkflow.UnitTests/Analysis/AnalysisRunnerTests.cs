using AlertIntake.AnalysisWorkflow.Analysis.Executors;
using AlertIntake.AnalysisWorkflow.Analysis.Services.Implementations;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services;
using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Incidents.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using OneOf;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Analysis;

public sealed class AnalysisRunnerTests
{
    [Fact]
    public async Task GivenIncident_WhenRun_ThenCollectsEvidence()
    {
        // Arrange
        CollectorReturns(CreateIncident());

        // Act
        await _sut.RunAsync(_incidentId, CancellationToken.None);

        // Assert
        await _evidenceCollector.Received(1).CollectAsync(_incidentId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenCollectorThrows_WhenRun_ThenThrows()
    {
        // Arrange
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        // Act
        var exception = await Record.ExceptionAsync(() => _sut.RunAsync(_incidentId, CancellationToken.None));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task GivenCollectorError_WhenRun_ThenThrows()
    {
        // Arrange
        CollectorReturns(new ErrorDto(IncidentErrors.NotFoundCode, "Alert was not found.",
            new Dictionary<string, string[]>(StringComparer.Ordinal)));

        // Act
        var exception = await Record.ExceptionAsync(() => _sut.RunAsync(_incidentId, CancellationToken.None));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task GivenIncident_WhenRun_ThenDiagnosesAfterEvidence()
    {
        // Arrange
        CollectorReturns(CreateIncident());

        // Act
        await _sut.RunAsync(_incidentId, CancellationToken.None);

        // Assert
        Received.InOrder(() =>
        {
            _ = _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>());
            _ = _diagnosisService.DiagnoseAsync(_incidentId, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task GivenDiagnosisError_WhenRun_ThenThrows()
    {
        // Arrange
        CollectorReturns(CreateIncident());
        DiagnosisReturns(NotFound());

        // Act
        var exception = await Record.ExceptionAsync(() => _sut.RunAsync(_incidentId, CancellationToken.None));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task GivenCollectorError_WhenRun_ThenDoesNotDiagnose()
    {
        // Arrange
        CollectorReturns(NotFound());

        // Act
        await Record.ExceptionAsync(() => _sut.RunAsync(_incidentId, CancellationToken.None));

        // Assert
        await _diagnosisService.DidNotReceive().DiagnoseAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    #region Arrange

    private readonly Guid _incidentId = Guid.NewGuid();
    private readonly IEvidenceCollector _evidenceCollector = Substitute.For<IEvidenceCollector>();
    private readonly IDiagnosisService _diagnosisService = Substitute.For<IDiagnosisService>();
    private readonly AnalysisRunner _sut;

    public AnalysisRunnerTests()
    {
        DiagnosisReturns(CreateIncident());
        _sut = new AnalysisRunner(
            new EvidenceExecutor(_evidenceCollector, NullLogger<EvidenceExecutor>.Instance),
            new DiagnosisExecutor(_diagnosisService, NullLogger<DiagnosisExecutor>.Instance));
    }

    private void CollectorReturns(OneOf<Incident, ErrorDto> outcome) =>
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(outcome);

    private void DiagnosisReturns(OneOf<Incident, ErrorDto> outcome) =>
        _diagnosisService.DiagnoseAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(outcome);

    private static Incident CreateIncident() =>
        Incident.Create("fp", new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal), DateTimeOffset.UnixEpoch, null, DateTimeOffset.UnixEpoch);

    private static ErrorDto NotFound() =>
        new(IncidentErrors.NotFoundCode, "Alert was not found.", new Dictionary<string, string[]>(StringComparer.Ordinal));

    #endregion
}
