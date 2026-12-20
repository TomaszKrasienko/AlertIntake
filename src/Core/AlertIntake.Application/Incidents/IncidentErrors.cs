namespace AlertIntake.Application.Incidents;

public static class IncidentErrors
{
    public const string NotFoundCode = "incidents.not_found";
    public const string ConcurrentUpdateCode = "incidents.concurrent_update";
    public const string NotFoundMessage = "Alert was not found.";
    public const string ConcurrentUpdateMessage = "Alert was changed in the meantime.";
}
