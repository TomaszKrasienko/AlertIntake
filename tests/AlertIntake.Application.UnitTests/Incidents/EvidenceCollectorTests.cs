using AlertIntake.Application.Common;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Incidents.Enums;
using AlertIntake.Application.Incidents.Services.Implementations;
using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Services;
using NSubstitute;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Incidents;

public sealed class EvidenceCollectorTests
{
    [Fact]
    public async Task GivenLogsFound_WhenCollect_ThenSavesCollectedEvidenceAndKeepsIncidentOpen()
    {
        // Arrange
        var incident = StoreIncident(ServiceLabels());
        LogsReturn(new LogsDto([new LogEntryDto(_now, "Error", "boom")], Truncated: true));

        // Act
        var result = await _sut.CollectAsync(incident.Id, CancellationToken.None);

        // Assert
        var updated = result.AsT0;
        var evidence = updated.Evidence.ShouldNotBeNull();
        evidence.Status.ShouldBe(EvidenceStatus.Collected);
        evidence.Entries.ShouldHaveSingleItem().ShouldBe(new EvidenceEntry(_now, "Error", "boom"));
        evidence.Truncated.ShouldBeTrue();
        evidence.CollectedAt.ShouldBe(_now);
        updated.Status.ShouldBe(IncidentStatus.Open);
        _repository.Received(1).TryReplace(incident, updated);
    }

    [Fact]
    public async Task GivenNoLogs_WhenCollect_ThenSavesNoLogsFoundEvidence()
    {
        // Arrange
        var incident = StoreIncident(ServiceLabels());
        LogsReturn(new LogsDto([], Truncated: false));

        // Act
        var result = await _sut.CollectAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Evidence.ShouldNotBeNull().Status.ShouldBe(EvidenceStatus.NoLogsFound);
        _repository.Received(1).TryReplace(incident, result.AsT0);
    }

    [Fact]
    public async Task GivenNoServiceLabel_WhenCollect_ThenReturnsNotCollectableEvidenceWithReasonAndDoesNotRequestLogs()
    {
        // Arrange
        var incident = StoreIncident(new Dictionary<string, string>(StringComparer.Ordinal) { ["alertname"] = "High5xx" });

        // Act
        var result = await _sut.CollectAsync(incident.Id, CancellationToken.None);

        // Assert
        var evidence = result.AsT0.Evidence.ShouldNotBeNull();
        evidence.Status.ShouldBe(EvidenceStatus.NotCollectable);
        evidence.Reason.ShouldBe("Label 'service' is missing.");
        await _logRetrievalService.DidNotReceive().GetAsync(Arg.Any<GetLogsDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenRejectedLabel_WhenCollect_ThenKeepsIncidentOpenWithNotCollectableEvidenceAndValidationMessage()
    {
        // Arrange
        var incident = StoreIncident(ServiceLabels());
        LogsReturn(new ErrorDto(LogErrors.InvalidRequestCode, "Log request is invalid.",
            new Dictionary<string, string[]>(StringComparer.Ordinal) { ["Service"] = ["Service is not allowed."] }));

        // Act
        var result = await _sut.CollectAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.Open);
        var evidence = result.AsT0.Evidence.ShouldNotBeNull();
        evidence.Status.ShouldBe(EvidenceStatus.NotCollectable);
        evidence.Reason.ShouldBe("Service is not allowed.");
    }

    [Fact]
    public async Task GivenServiceAndEnvironment_WhenCollect_ThenRequestsLogsForServiceEnvironmentAndStartTime()
    {
        // Arrange
        var labels = ServiceLabels();
        labels["environment"] = "prod";
        labels["instance"] = "10.0.0.1";
        var incident = StoreIncident(labels);
        LogsReturn(new LogsDto([], Truncated: false));

        // Act
        await _sut.CollectAsync(incident.Id, CancellationToken.None);

        // Assert
        await _logRetrievalService.Received(1).GetAsync(
            new GetLogsDto("orders", "prod", _startsAt), CancellationToken.None);
    }

    [Fact]
    public async Task GivenLogSourceError_WhenCollect_ThenSavesNeedsHumanWithErrorMessageAfterSingleLogRequest()
    {
        // Arrange
        var incident = StoreIncident(ServiceLabels());
        LogsReturn(new ErrorDto(LogErrors.SourceUnavailableCode, "Seq returned 503.",
            new Dictionary<string, string[]>(StringComparer.Ordinal)));

        // Act
        var result = await _sut.CollectAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT0.Status.ShouldBe(IncidentStatus.NeedsHuman);
        result.AsT0.NeedsHumanReason.ShouldBe("Seq returned 503.");
        _repository.Received(1).TryReplace(incident, result.AsT0);
        await _logRetrievalService.Received(1).GetAsync(Arg.Any<GetLogsDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenUnknownIncident_WhenCollect_ThenNotFoundError()
    {
        // Act
        var result = await _sut.CollectAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(IncidentErrors.NotFoundCode);
    }

    [Fact]
    public async Task GivenIncidentChangedConcurrently_WhenCollect_ThenConcurrentUpdateError()
    {
        // Arrange
        var incident = StoreIncident(ServiceLabels());
        LogsReturn(new LogsDto([], Truncated: false));
        _repository.TryReplace(Arg.Any<Incident>(), Arg.Any<Incident>()).Returns(false);

        // Act
        var result = await _sut.CollectAsync(incident.Id, CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(IncidentErrors.ConcurrentUpdateCode);
    }

    #region Arrange

    private readonly DateTimeOffset _now = new(2026, 12, 12, 10, 30, 0, TimeSpan.Zero);
    private readonly DateTimeOffset _startsAt = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private readonly IIncidentRepository _repository = Substitute.For<IIncidentRepository>();
    private readonly ILogRetrievalService _logRetrievalService = Substitute.For<ILogRetrievalService>();
    private readonly TimeProvider _clock = Substitute.For<TimeProvider>();
    private readonly EvidenceCollector _sut;

    public EvidenceCollectorTests()
    {
        _clock.GetUtcNow().Returns(_now);
        _repository.TryReplace(Arg.Any<Incident>(), Arg.Any<Incident>()).Returns(true);
        _sut = new EvidenceCollector(_repository, _logRetrievalService, _clock);
    }

    private static Dictionary<string, string> ServiceLabels() => new(StringComparer.Ordinal) { ["service"] = "orders" };

    private Incident StoreIncident(Dictionary<string, string> labels)
    {
        var incident = Incident.Create("fp", labels, new Dictionary<string, string>(StringComparer.Ordinal),
            _startsAt, null, _startsAt);
        _repository.GetById(incident.Id).Returns(incident);
        return incident;
    }

    private void LogsReturn(OneOf.OneOf<LogsDto, ErrorDto> outcome) =>
        _logRetrievalService.GetAsync(Arg.Any<GetLogsDto>(), Arg.Any<CancellationToken>()).Returns(outcome);

    #endregion
}
