namespace AlertIntake.Ui.Testing;

/// <summary>Error codes of the testing workflow (sending test alerts to the API).</summary>
public static class TestingErrors
{
    public const string ApiUnreachableCode = "testing.api_unreachable";
    public const string UnexpectedStatusCode = "testing.unexpected_status";
}
