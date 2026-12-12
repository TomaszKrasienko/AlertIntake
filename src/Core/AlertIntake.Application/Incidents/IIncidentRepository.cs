namespace AlertIntake.Application.Incidents;

public interface IIncidentRepository
{
    /// <summary>
    /// Stores the incident unless one with the same fingerprint is still unresolved
    /// (open or waiting for a human). Atomic.
    /// </summary>
    bool TryAddOpen(Incident incident);

    Incident? FindOpenByFingerprint(string fingerprint);

    IReadOnlyCollection<Incident> GetAll();

    Incident? GetById(Guid id);

    /// <summary>Replaces <paramref name="current"/> with <paramref name="updated"/>; false if the stored instance changed. Atomic.</summary>
    bool TryReplace(Incident current, Incident updated);
}
