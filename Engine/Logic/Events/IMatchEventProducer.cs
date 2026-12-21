using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.Events;

/// <summary>
/// Applies an initial event and drains all queued successor events.
/// </summary>
public interface IMatchEventProducer
{
    /// <summary>
    /// Applies and collects the initial event and queued successors.
    /// </summary>
    /// <param name="event">
    /// The event to process.
    /// </param>
    /// <returns>
    /// All applied events in their application order.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="event"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="EngineException">
    /// A game error occurred while applying an event or producing its successors.
    /// </exception>
    public IReadOnlyList<IMatchEvent> Produce(IMatchEvent @event);
}
