namespace AlertIntake.Application.Incidents.Services;

/// <summary>Ids of newly stored incidents that wait for analysis.</summary>
public interface IIncidentQueue
{
    /// <summary>Never blocks the caller.</summary>
    void Enqueue(Guid incidentId);

    IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken);
}
