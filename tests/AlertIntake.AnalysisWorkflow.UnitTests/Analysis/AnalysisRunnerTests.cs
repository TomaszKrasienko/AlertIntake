using AlertIntake.AnalysisWorkflow.Analysis.Executors;
using AlertIntake.AnalysisWorkflow.Analysis.Services.Implementations;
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
        CollectorReturns(Incident.Create("fp", new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal), DateTimeOffset.UnixEpoch, null, DateTimeOffset.UnixEpoch));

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

    #region Arrange

    private readonly Guid _incidentId = Guid.NewGuid();
    private readonly IEvidenceCollector _evidenceCollector = Substitute.For<IEvidenceCollector>();
    private readonly AnalysisRunner _sut;

    public AnalysisRunnerTests()
    {
        _sut = new AnalysisRunner(new EvidenceExecutor(_evidenceCollector, NullLogger<EvidenceExecutor>.Instance));
    }

    private void CollectorReturns(OneOf<Incident, ErrorDto> outcome) =>
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(outcome);

    #endregion
}
