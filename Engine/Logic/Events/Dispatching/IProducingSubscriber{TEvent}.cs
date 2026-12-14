using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;

/// <summary>
/// Defines a subscriber that produces successor events.
/// </summary>
/// <typeparam name="TEvent">
/// The handled event type.
/// </typeparam>
public interface IProducingSubscriber<TEvent>
    where TEvent : IMatchEvent
{
    /// <summary>
    /// Queues successor events for the given event and state.
    /// </summary>
    /// <param name="event">
    /// The event to process.
    /// </param>
    /// <param name="readOnlyGameState">
    /// The read-only match state.
    /// </param>
    /// <param name="eventBusWriter">
    /// The queue writer for successor events.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="event"/>, <paramref name="readOnlyGameState"/>, or
    /// <paramref name="eventBusWriter"/> is <see langword="null"/>.
    /// </exception>
    public void OnEvent(
        TEvent @event,
        IReadOnlyMatchState readOnlyGameState,
        IMatchEventBusWriter eventBusWriter);
}