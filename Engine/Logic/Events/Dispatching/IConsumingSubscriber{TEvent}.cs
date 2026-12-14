using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;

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
    /// <exception cref="ArgumentNullException">
    /// <paramref name="event"/> or <paramref name="gameState"/> is
    /// <see langword="null"/>.
    /// </exception>
    public void OnEvent(TEvent @event, IMatchState gameState);
}