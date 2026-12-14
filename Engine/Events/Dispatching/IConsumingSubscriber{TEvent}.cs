using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Events.Dispatching;

/// <summary>
/// Applies a domain event to mutable match state.
/// </summary>
/// <typeparam name="TEvent">
/// The handled event type.
/// </typeparam>
public interface IConsumingSubscriber<TEvent>
    where TEvent : IMatchEvent
{
    /// <summary>
    /// Applies the event to match state.
    /// </summary>
    /// <param name="event">
    /// The event to process.
    /// </param>
    /// <param name="gameState">
    /// The match state.
    /// </param>
    public void OnEvent(TEvent @event, IMatchState gameState);
}