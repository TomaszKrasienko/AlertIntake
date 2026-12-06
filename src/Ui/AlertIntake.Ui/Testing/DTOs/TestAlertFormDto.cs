using AlertIntake.Ui.Testing.Enums;

namespace AlertIntake.Ui.Testing.DTOs;

/// <summary>Form model for a test alert. Not validated client-side, so invalid alerts can be sent on purpose.</summary>
public sealed class TestAlertFormDto
{
    public string AlertName { get; set; } = "High5xx";

    public string Service { get; set; } = "orders";

    public string Summary { get; set; } = "5xx rate above threshold";

    public string Fingerprint { get; set; } = string.Empty;

    public TestAlertStatus Status { get; set; } = TestAlertStatus.Firing;
}
