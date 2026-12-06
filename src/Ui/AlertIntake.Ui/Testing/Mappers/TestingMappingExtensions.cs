using AlertIntake.Ui.Testing.DTOs;
using AlertIntake.Ui.Testing.Enums;

namespace AlertIntake.Ui.Testing.Mappers;

public static class TestingMappingExtensions
{
    public static AlertmanagerWebhookRequestDto ToWebhookRequest(this TestAlertFormDto form, DateTimeOffset startsAt)
    {
        var status = form.Status.ToWebhookStatus();

        var alert = new AlertmanagerAlertDto(
            status,
            form.Fingerprint,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["alertname"] = form.AlertName,
                ["service"] = form.Service,
            },
            new Dictionary<string, string>(StringComparer.Ordinal) { ["summary"] = form.Summary },
            startsAt,
            AlertmanagerWebhook.GeneratorUrl);

        return new AlertmanagerWebhookRequestDto(
            AlertmanagerWebhook.Version,
            $"{{}}:{{alertname=\"{form.AlertName}\"}}",
            status,
            AlertmanagerWebhook.Receiver,
            [alert]);
    }

    private static string ToWebhookStatus(this TestAlertStatus status) => status switch
    {
        TestAlertStatus.Resolved => AlertmanagerWebhook.ResolvedStatus,
        _ => AlertmanagerWebhook.FiringStatus,
    };
}
