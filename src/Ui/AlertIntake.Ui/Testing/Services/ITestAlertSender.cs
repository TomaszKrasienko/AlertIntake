using AlertIntake.Ui.Common;
using AlertIntake.Ui.Testing.DTOs;
using OneOf;

namespace AlertIntake.Ui.Testing.Services;

/// <summary>Sends test alerts to the AlertIntake API Alertmanager endpoint.</summary>
public interface ITestAlertSender
{
    Task<OneOf<SendAlertResultDto, ErrorDto>> SendAsync(AlertmanagerWebhookRequestDto webhook, CancellationToken cancellationToken);
}
