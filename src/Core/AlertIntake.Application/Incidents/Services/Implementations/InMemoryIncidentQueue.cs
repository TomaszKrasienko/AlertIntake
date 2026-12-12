using System.Diagnostics.CodeAnalysis;
using System.Threading.Channels;

namespace AlertIntake.Application.Incidents.Services.Implementations;

/// <summary>Unbounded in-memory queue; waiting incidents are lost on restart.</summary>
[ExcludeFromCodeCoverage]
public sealed class InMemoryIncidentQueue : IIncidentQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();

    // an unbounded channel that is never completed always accepts the item
    public void Enqueue(Guid incidentId) => _channel.Writer.TryWrite(incidentId);

    public IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
