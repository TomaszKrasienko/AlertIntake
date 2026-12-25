using AlertIntake.AnalysisWorkflow.Analysis.Executors;
using AlertIntake.AnalysisWorkflow.Analysis.Services.Implementations;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services;
using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Incidents.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Analysis;

public sealed class AnalysisRunnerTests
{
    [Fact]
    public async Task GivenIncident_WhenRun_ThenCollectsEvidence()
    {
        // Arrange
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateIncident());

        // Act
        await _analysisRunner.RunAsync(_incidentId, CancellationToken.None);

        // Assert
        await _evidenceCollector.Received(1).CollectAsync(_incidentId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenIncident_WhenRun_ThenDiagnosesAfterEvidence()
    {
        // Arrange
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateIncident());

        // Act
        await _analysisRunner.RunAsync(_incidentId, CancellationToken.None);

        // Assert
        Received.InOrder(() =>
        {
            _ = _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>());
            _ = _diagnosisService.DiagnoseAsync(_incidentId, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task GivenCollectorThrows_WhenRun_ThenThrows()
    {
        // Arrange
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        // Act
        var exception = await Record.ExceptionAsync(() => _analysisRunner.RunAsync(_incidentId, CancellationToken.None));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task GivenCollectorError_WhenRun_ThenThrows()
    {
        // Arrange
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateNotFoundError());

        // Act
        var exception = await Record.ExceptionAsync(() => _analysisRunner.RunAsync(_incidentId, CancellationToken.None));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task GivenCollectorError_WhenRun_ThenDoesNotDiagnose()
    {
        // Arrange
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateNotFoundError());

        // Act
        await Record.ExceptionAsync(() => _analysisRunner.RunAsync(_incidentId, CancellationToken.None));

        // Assert
        await _diagnosisService.DidNotReceive().DiagnoseAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenDiagnosisError_WhenRun_ThenThrows()
    {
        // Arrange
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateIncident());
        _diagnosisService.DiagnoseAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateNotFoundError());

        // Act
        var exception = await Record.ExceptionAsync(() => _analysisRunner.RunAsync(_incidentId, CancellationToken.None));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task GivenIncident_WhenRun_ThenAnalyzesCodeAfterDiagnosis()
    {
        // Arrange
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateIncident());

        // Act
        await _analysisRunner.RunAsync(_incidentId, CancellationToken.None);

        // Assert
        Received.InOrder(() =>
        {
            _ = _diagnosisService.DiagnoseAsync(_incidentId, Arg.Any<CancellationToken>());
            _ = _codeAnalysisService.AnalyzeAsync(_incidentId, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task GivenDiagnosisError_WhenRun_ThenDoesNotAnalyzeCode()
    {
        // Arrange
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateIncident());
        _diagnosisService.DiagnoseAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateNotFoundError());

        // Act
        await Record.ExceptionAsync(() => _analysisRunner.RunAsync(_incidentId, CancellationToken.None));

        // Assert
        await _codeAnalysisService.DidNotReceive().AnalyzeAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenCodeAnalysisError_WhenRun_ThenThrows()
    {
        // Arrange
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateIncident());
        _codeAnalysisService.AnalyzeAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateNotFoundError());

        // Act
        var exception = await Record.ExceptionAsync(() => _analysisRunner.RunAsync(_incidentId, CancellationToken.None));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
    }

    #region Arrange

    private readonly Guid _incidentId = Guid.NewGuid();
    private readonly IEvidenceCollector _evidenceCollector = Substitute.For<IEvidenceCollector>();
    private readonly IDiagnosisService _diagnosisService = Substitute.For<IDiagnosisService>();
    private readonly ICodeAnalysisService _codeAnalysisService = Substitute.For<ICodeAnalysisService>();
    private readonly AnalysisRunner _analysisRunner;

    public AnalysisRunnerTests()
    {
        _diagnosisService.DiagnoseAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateIncident());
        _codeAnalysisService.AnalyzeAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateIncident());
        _analysisRunner = new AnalysisRunner(
            new EvidenceExecutor(_evidenceCollector, NullLogger<EvidenceExecutor>.Instance),
            new DiagnosisExecutor(_diagnosisService, NullLogger<DiagnosisExecutor>.Instance),
            new CodeAnalysisExecutor(_codeAnalysisService, NullLogger<CodeAnalysisExecutor>.Instance));
    }

    private static Incident CreateIncident()
        => Incident.Create("fp", new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal), DateTimeOffset.UnixEpoch, null, DateTimeOffset.UnixEpoch);

    private static ErrorDto CreateNotFoundError()
        => new(IncidentErrors.NotFoundCode, "Alert was not found.", new Dictionary<string, string[]>(StringComparer.Ordinal));

    #endregion
}
