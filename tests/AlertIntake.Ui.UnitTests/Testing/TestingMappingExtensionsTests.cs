using AlertIntake.Ui.Testing;
using AlertIntake.Ui.Testing.DTOs;
using AlertIntake.Ui.Testing.Enums;
using AlertIntake.Ui.Testing.Mappers;
using Shouldly;

namespace AlertIntake.Ui.UnitTests.Testing;

public sealed class TestingMappingExtensionsTests
{
    [Fact]
    public void GivenFiringForm_WhenToWebhookRequest_ThenReturnsVersion4FiringWebhookWithReceiverGroupKeyAndSingleAlert()
    {
        // Arrange
        var form = CreateForm(TestAlertStatus.Firing);

        // Act
        var webhook = form.ToWebhookRequest(_startsAt);

        // Assert
        webhook.Version.ShouldBe(AlertmanagerWebhook.Version);
        webhook.Status.ShouldBe(AlertmanagerWebhook.FiringStatus);
        webhook.Receiver.ShouldBe(AlertmanagerWebhook.Receiver);
        webhook.GroupKey.ShouldBe("{}:{alertname=\"High5xx\"}");
        webhook.Alerts.Count.ShouldBe(1);
    }

    [Fact]
    public void GivenForm_WhenToWebhookRequest_ThenReturnsAlertWithFormValuesStartTimeAndGeneratorUrl()
    {
        // Arrange
        var form = CreateForm(TestAlertStatus.Firing);

        // Act
        var alert = form.ToWebhookRequest(_startsAt).Alerts[0];

        // Assert
        alert.Status.ShouldBe(AlertmanagerWebhook.FiringStatus);
        alert.Fingerprint.ShouldBe(form.Fingerprint);
        alert.Labels["alertname"].ShouldBe(form.AlertName);
        alert.Labels["service"].ShouldBe(form.Service);
        alert.Annotations["summary"].ShouldBe(form.Summary);
        alert.StartsAt.ShouldBe(_startsAt);
        alert.GeneratorUrl.ShouldBe(AlertmanagerWebhook.GeneratorUrl);
    }

    [Fact]
    public void GivenResolvedForm_WhenToWebhookRequest_ThenWebhookAndAlertAreResolved()
    {
        // Arrange
        var form = CreateForm(TestAlertStatus.Resolved);

        // Act
        var webhook = form.ToWebhookRequest(_startsAt);

        // Assert
        webhook.Status.ShouldBe(AlertmanagerWebhook.ResolvedStatus);
        webhook.Alerts[0].Status.ShouldBe(AlertmanagerWebhook.ResolvedStatus);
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
