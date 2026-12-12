using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace AlertIntake.Application.Incidents;

[ExcludeFromCodeCoverage]
public sealed class InMemoryIncidentRepository : IIncidentRepository
{
    private readonly ConcurrentDictionary<string, Incident> _openByFingerprint = new(StringComparer.Ordinal);

    public bool TryAddOpen(Incident incident) => _openByFingerprint.TryAdd(incident.Fingerprint, incident);

    public Incident? FindOpenByFingerprint(string fingerprint) => _openByFingerprint.GetValueOrDefault(fingerprint);

    public IReadOnlyCollection<Incident> GetAll() => _openByFingerprint.Values.ToArray();

    public Incident? GetById(Guid id) => _openByFingerprint.Values.FirstOrDefault(incident => incident.Id == id);
}
