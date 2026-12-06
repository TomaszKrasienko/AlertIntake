using AlertIntake.Ui.Testing.DTOs;
using AlertIntake.Ui.Testing.Enums;

namespace AlertIntake.Ui.Testing.Mappers;

public static class TestingMappingExtensions
{
    private const string Receiver = "alert-intake";
    private const string GeneratorUrl = "http://prometheus/graph";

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
            GeneratorUrl);

        return new AlertmanagerWebhookRequestDto(
            "4",
            $"{{}}:{{alertname=\"{form.AlertName}\"}}",
            status,
            Receiver,
            [alert]);
    }

    private static string ToWebhookStatus(this TestAlertStatus status) => status switch
    {
        TestAlertStatus.Resolved => "resolved",
        _ => "firing",
    };
}
