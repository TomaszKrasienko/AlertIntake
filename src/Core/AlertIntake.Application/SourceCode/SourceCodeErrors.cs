namespace AlertIntake.Application.SourceCode;

public static class SourceCodeErrors
{
    public const string RepositoryNotConfiguredCode = "source_code.repository_not_configured";
    public const string RepositoryNotConfiguredMessage = "No repository is configured for the service.";

    public const string FetchFailedCode = "source_code.fetch_failed";
    public const string FetchFailedMessage = "Source code could not be fetched.";
}
