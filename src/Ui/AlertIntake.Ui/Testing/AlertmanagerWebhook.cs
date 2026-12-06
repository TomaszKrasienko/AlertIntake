namespace AlertIntake.Ui.Testing;

/// <summary>Fixed values of the Alertmanager webhook (v4) payloads built by the testing workflow.</summary>
public static class AlertmanagerWebhook
{
    public const string Version = "4";
    public const string Receiver = "alert-intake";
    public const string GeneratorUrl = "http://prometheus/graph";
    public const string FiringStatus = "firing";
    public const string ResolvedStatus = "resolved";
}
