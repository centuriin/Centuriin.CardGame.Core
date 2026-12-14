using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.Events;

/// <summary>
/// Queues domain events for subsequent processing.
/// </summary>
public interface IMatchEventBusWriter
{
    /// <summary>
    /// Appends an event to the end of the queue.
    /// </summary>
    /// <param name="event">
    /// The event to process.
    /// </param>
    public void Write(IMatchEvent @event);
}