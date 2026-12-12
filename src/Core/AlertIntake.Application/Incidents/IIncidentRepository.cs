namespace AlertIntake.Application.Incidents;

public interface IIncidentRepository
{
    /// <summary>Stores the incident unless an open incident with the same fingerprint exists. Atomic.</summary>
    bool TryAddOpen(Incident incident);

    Incident? FindOpenByFingerprint(string fingerprint);

    IReadOnlyCollection<Incident> GetAll();

    Incident? GetById(Guid id);
}
