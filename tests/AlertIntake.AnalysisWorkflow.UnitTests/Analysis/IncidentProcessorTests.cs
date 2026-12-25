using AlertIntake.AnalysisWorkflow.Analysis.Services;
using AlertIntake.AnalysisWorkflow.Analysis.Services.Implementations;
using AlertIntake.Application.Incidents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Analysis;

public sealed class IncidentProcessorTests
{
    [Fact]
    public async Task GivenIncidentId_WhenProcess_ThenRunsAnalysis()
    {
        // Act
        await _incidentProcessor.ProcessAsync(_incidentId, CancellationToken.None);

        // Assert
        await _analysisRunner.Received(1).RunAsync(_incidentId, CancellationToken.None);
    }

    [Fact]
    public async Task GivenFailingRun_WhenProcess_ThenDoesNotThrow()
    {
        // Arrange
        _analysisRunner.RunAsync(_incidentId, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));

        // Act
        var exception = await Record.ExceptionAsync(() => _incidentProcessor.ProcessAsync(_incidentId, CancellationToken.None));

        // Assert
        exception.ShouldBeNull();
    }

    [Fact]
    public async Task GivenFailingRun_WhenProcess_ThenSavesNeedsHumanWithGenericReasonWithoutExceptionText()
    {
        // Arrange
        var incident = Incident.Create("fp", new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal), DateTimeOffset.UnixEpoch, null, DateTimeOffset.UnixEpoch);
        _repository.GetById(incident.Id).Returns(incident);
        _analysisRunner.RunAsync(incident.Id, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("password=1"));

        // Act
        await _incidentProcessor.ProcessAsync(incident.Id, CancellationToken.None);

        // Assert
        _repository.Received(1).TryReplace(incident, Arg.Is<Incident>(updated =>
            updated.Status == IncidentStatus.NeedsHuman && updated.NeedsHumanReason == "Analysis workflow failed."));
    }

    #region Arrange

    private readonly Guid _incidentId = Guid.NewGuid();
    private readonly IIncidentRepository _repository = Substitute.For<IIncidentRepository>();
    private readonly IAnalysisRunner _analysisRunner = Substitute.For<IAnalysisRunner>();
    private readonly IncidentProcessor _incidentProcessor;

    public IncidentProcessorTests()
    {
        var provider = new ServiceCollection().AddSingleton(_analysisRunner).BuildServiceProvider();
        _incidentProcessor = new IncidentProcessor(
            provider.GetRequiredService<IServiceScopeFactory>(),
            _repository,
            NullLogger<IncidentProcessor>.Instance);
    }

    #endregion
}
