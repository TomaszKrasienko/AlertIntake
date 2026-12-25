using AlertIntake.Ui.Alerts.DTOs;
using AlertIntake.Ui.Alerts.Enums;
using AlertIntake.Ui.Alerts.Mappers;
using AlertIntake.Ui.Common;
using OneOf;
using Shouldly;

namespace AlertIntake.Ui.UnitTests.Alerts;

public sealed class AlertsMappingExtensionsTests
{
    [Fact]
    public void GivenAlerts_WhenToListState_ThenReturnsLoadedStateWithAlertsAndNoError()
    {
        // Arrange
        var alert = CreateAlert();
        var outcome = OneOf<IReadOnlyList<AlertDto>, ErrorDto>.FromT0([alert]);

        // Act
        var state = outcome.ToListState();

        // Assert
        state.Status.ShouldBe(AlertListStatus.Loaded);
        state.Alerts.ShouldHaveSingleItem().ShouldBe(alert);
        state.Error.ShouldBeNull();
    }

    [Fact]
    public void GivenError_WhenToListState_ThenReturnsUnavailableStateWithErrorAndNoAlerts()
    {
        // Arrange
        var error = new ErrorDto("alerts.api_unreachable", "API is unreachable.",
            new Dictionary<string, string[]>(StringComparer.Ordinal));
        var outcome = OneOf<IReadOnlyList<AlertDto>, ErrorDto>.FromT1(error);

        // Act
        var state = outcome.ToListState();

        // Assert
        state.Status.ShouldBe(AlertListStatus.Unavailable);
        state.Alerts.ShouldBeEmpty();
        state.Error.ShouldBe(error);
    }

    [Fact]
    public void GivenNoAlerts_WhenToListState_ThenReturnsEmptyStateWithoutAlertsOrError()
    {
        // Arrange
        var outcome = OneOf<IReadOnlyList<AlertDto>, ErrorDto>.FromT0([]);

        // Act
        var state = outcome.ToListState();

        // Assert
        state.Status.ShouldBe(AlertListStatus.Empty);
        state.Alerts.ShouldBeEmpty();
        state.Error.ShouldBeNull();
    }

    [Fact]
    public void GivenAlertWithLabels_WhenToRow_ThenReturnsRowWithAlertNameServiceAndAlertFields()
    {
        // Arrange
        var alert = CreateAlert();

        // Act
        var row = alert.ToRow();

        // Assert
        row.ShouldBe(new AlertRowDto(alert.Id, "High5xx", "orders", alert.Status, alert.StartsAt, alert.CreatedAt));
    }

    [Fact]
    public void GivenAlertWithoutLabels_WhenToRow_ThenShowsDash()
    {
        // Arrange
        var alert = CreateAlert() with { Labels = new Dictionary<string, string>(StringComparer.Ordinal) };

        // Act
        var row = alert.ToRow();

        // Assert
        row.AlertName.ShouldBe("-");
        row.Service.ShouldBe("-");
    }

    [Fact]
    public void GivenCollectedEvidence_WhenToEvidenceView_ThenReturnsCollectedViewWithEntriesAndTruncatedFlag()
    {
        // Arrange
        var entry = new LogEntryDto(DateTimeOffset.UnixEpoch, "Error", "boom");
        var alert = CreateDetails(CreateLogEvidence(CollectedStatus, null, [entry], truncated: true));

        // Act
        var view = alert.ToEvidenceView();

        // Assert
        view.State.ShouldBe(EvidenceViewState.Collected);
        view.Entries.ShouldHaveSingleItem().ShouldBe(entry);
        view.Truncated.ShouldBeTrue();
    }

    [Fact]
    public void GivenNeedsHuman_WhenToEvidenceView_ThenNeedsHumanWithReason()
    {
        // Arrange
        var alert = CreateDetails(evidence: null) with { Status = NeedsHumanStatus, NeedsHumanReason = "Seq returned 503." };

        // Act
        var view = alert.ToEvidenceView();

        // Assert
        view.State.ShouldBe(EvidenceViewState.NeedsHuman);
        view.Reason.ShouldBe("Seq returned 503.");
    }

    [Fact]
    public void GivenNoEvidenceAndOpen_WhenToEvidenceView_ThenReturnsNotCollectedYetViewWithoutEntries()
    {
        // Arrange
        var alert = CreateDetails(evidence: null);

        // Act
        var view = alert.ToEvidenceView();

        // Assert
        view.State.ShouldBe(EvidenceViewState.NotCollectedYet);
        view.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void GivenNoLogsFound_WhenToEvidenceView_ThenNoLogsFound()
    {
        // Arrange
        var alert = CreateDetails(CreateLogEvidence(NoLogsFoundStatus, null, [], truncated: false));

        // Act
        var view = alert.ToEvidenceView();

        // Assert
        view.State.ShouldBe(EvidenceViewState.NoLogsFound);
    }

    [Fact]
    public void GivenNotCollectable_WhenToEvidenceView_ThenNotCollectableWithReason()
    {
        // Arrange
        var alert = CreateDetails(CreateLogEvidence(NotCollectableStatus, "Label 'service' is missing.", [], truncated: false));

        // Act
        var view = alert.ToEvidenceView();

        // Assert
        view.State.ShouldBe(EvidenceViewState.NotCollectable);
        view.Reason.ShouldBe("Label 'service' is missing.");
    }

    [Fact]
    public void GivenDiagnosis_WhenToDiagnosisText_ThenDiagnosis()
    {
        // Arrange
        var alert = CreateDetails(evidence: null) with { Status = DiagnosedStatus, Diagnosis = "Database pool exhausted." };

        // Act
        var text = alert.ToDiagnosisText();

        // Assert
        text.ShouldBe("Database pool exhausted.");
    }

    [Fact]
    public void GivenOpenWithoutDiagnosis_WhenToDiagnosisText_ThenNotDiagnosedYet()
    {
        // Arrange
        var alert = CreateDetails(evidence: null);

        // Act
        var text = alert.ToDiagnosisText();

        // Assert
        text.ShouldBe("Not diagnosed yet. Select the alert again in a moment.");
    }

    [Fact]
    public void GivenNeedsHumanWithoutDiagnosis_WhenToDiagnosisText_ThenNoDiagnosis()
    {
        // Arrange
        var alert = CreateDetails(evidence: null) with { Status = NeedsHumanStatus };

        // Act
        var text = alert.ToDiagnosisText();

        // Assert
        text.ShouldBe("No diagnosis.");
    }

    [Fact]
    public void GivenLineRange_WhenToLocationText_ThenReturnsPathWithRange()
    {
        // Arrange
        var location = new CodeLocationDto("src/Orders.cs", 10, 12);

        // Act
        var text = location.ToLocationText();

        // Assert
        text.ShouldBe("src/Orders.cs:10-12");
    }

    [Fact]
    public void GivenSingleLine_WhenToLocationText_ThenReturnsPathWithLine()
    {
        // Arrange
        var location = new CodeLocationDto("src/Orders.cs", 10, 10);

        // Act
        var text = location.ToLocationText();

        // Assert
        text.ShouldBe("src/Orders.cs:10");
    }

    #region Arrange

    private const string OpenStatus = "Open";
    private const string NeedsHumanStatus = "NeedsHuman";
    private const string DiagnosedStatus = "Diagnosed";
    private const string CollectedStatus = "Collected";
    private const string NoLogsFoundStatus = "NoLogsFound";
    private const string NotCollectableStatus = "NotCollectable";

    private static LogEvidenceDto CreateLogEvidence(string status, string? reason, LogEntryDto[] entries, bool truncated)
        => new(status, reason, entries, truncated, DateTimeOffset.UnixEpoch);

    private static AlertDetailsDto CreateDetails(LogEvidenceDto? evidence)
        => new(
            Guid.NewGuid(),
            "fp",
            OpenStatus,
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal),
            DateTimeOffset.UnixEpoch,
            null,
            DateTimeOffset.UnixEpoch,
            null,
            evidence,
            null,
            null);

    private static AlertDto CreateAlert()
        => new(
            Guid.NewGuid(),
            "fp",
            OpenStatus,
            new Dictionary<string, string>(StringComparer.Ordinal) { ["alertname"] = "High5xx", ["service"] = "orders" },
            new Dictionary<string, string>(StringComparer.Ordinal),
            new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
            null,
            new DateTimeOffset(2026, 12, 1, 10, 1, 0, TimeSpan.Zero));

    #endregion
}
