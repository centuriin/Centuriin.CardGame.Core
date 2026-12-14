using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.Events;

/// <summary>
/// Queues domain events in first-in, first-out order within a match.
/// </summary>
public sealed class MatchEventBus : IMatchEventBus
{
    private readonly Queue<IMatchEvent> _queue = [];

    /// <inheritdoc/>
    public bool TryRead(out IMatchEvent @event) => _queue.TryDequeue(out @event!);

    /// <inheritdoc/>
    public void Write(IMatchEvent @event) => _queue.Enqueue(@event);
}