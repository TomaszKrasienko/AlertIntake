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
    public void GivenAlerts_WhenToListState_ThenLoaded()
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
    public void GivenNoAlerts_WhenToListState_ThenEmpty()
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
    public void GivenError_WhenToListState_ThenUnavailableWithError()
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
    public void GivenAlertWithLabels_WhenToRow_ThenShowsAlertNameAndService()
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

    #region Arrange

    private static AlertDto CreateAlert() =>
        new(
            Guid.NewGuid(),
            "fp",
            "Open",
            new Dictionary<string, string>(StringComparer.Ordinal) { ["alertname"] = "High5xx", ["service"] = "orders" },
            new Dictionary<string, string>(StringComparer.Ordinal),
            new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
            null,
            new DateTimeOffset(2026, 12, 1, 10, 1, 0, TimeSpan.Zero));

    #endregion
}
