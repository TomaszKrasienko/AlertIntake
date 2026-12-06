using AlertIntake.Ui.Testing.DTOs;
using AlertIntake.Ui.Testing.Enums;
using AlertIntake.Ui.Testing.Mappers;
using Shouldly;

namespace AlertIntake.Ui.UnitTests.Testing;

public sealed class TestingMappingExtensionsTests
{
    [Fact]
    public void GivenFiringForm_WhenToWebhookRequest_ThenBuildsVersion4FiringWebhook()
    {
        // Arrange
        var form = CreateForm(TestAlertStatus.Firing);

        // Act
        var webhook = form.ToWebhookRequest(_startsAt);

        // Assert
        webhook.Version.ShouldBe("4");
        webhook.Status.ShouldBe("firing");
        webhook.Receiver.ShouldBe("alert-intake");
        webhook.GroupKey.ShouldBe("{}:{alertname=\"High5xx\"}");
        webhook.Alerts.Count.ShouldBe(1);
    }

    [Fact]
    public void GivenForm_WhenToWebhookRequest_ThenAlertCarriesFormValues()
    {
        // Arrange
        var form = CreateForm(TestAlertStatus.Firing);

        // Act
        var alert = form.ToWebhookRequest(_startsAt).Alerts[0];

        // Assert
        alert.Status.ShouldBe("firing");
        alert.Fingerprint.ShouldBe("abc123");
        alert.Labels["alertname"].ShouldBe("High5xx");
        alert.Labels["service"].ShouldBe("orders");
        alert.Annotations["summary"].ShouldBe("5xx rate above threshold");
        alert.StartsAt.ShouldBe(_startsAt);
        alert.GeneratorUrl.ShouldBe("http://prometheus/graph");
    }

    [Fact]
    public void GivenResolvedForm_WhenToWebhookRequest_ThenWebhookAndAlertAreResolved()
    {
        // Arrange
        var form = CreateForm(TestAlertStatus.Resolved);

        // Act
        var webhook = form.ToWebhookRequest(_startsAt);

        // Assert
        webhook.Status.ShouldBe("resolved");
        webhook.Alerts[0].Status.ShouldBe("resolved");
    }

    #region Arrange

    private readonly DateTimeOffset _startsAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private static TestAlertFormDto CreateForm(TestAlertStatus status) => new()
    {
        AlertName = "High5xx",
        Service = "orders",
        Summary = "5xx rate above threshold",
        Fingerprint = "abc123",
        Status = status,
    };

    #endregion
}
