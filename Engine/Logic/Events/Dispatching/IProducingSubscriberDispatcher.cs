using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;

/// <summary>
/// Delivers domain events to subscribers that produce successor events.
/// </summary>
public interface IProducingSubscriberDispatcher
{
    /// <summary>
    /// Delivers a domain event to subscribers of compatible event types.
    /// </summary>
    /// <param name="event">
    /// The event to process.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="event"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// The dispatcher has been disposed.
    /// </exception>
    /// <exception cref="EngineException">
    /// A subscriber could not produce successor events.
    /// </exception>
    /// <remarks>
    /// Visits compatible types and each type's subscribers in registration order.
    /// </remarks>
    public void Publish(IMatchEvent @event);

    /// <summary>
    /// Adds an event subscriber to the dispatcher.
    /// </summary>
    /// <typeparam name="TEvent">
    /// The handled event type.
    /// </typeparam>
    /// <param name="subscriber">
    /// The subscriber.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="subscriber"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// The dispatcher has been disposed.
    /// </exception>
    public void Register<TEvent>(IProducingSubscriber<TEvent> subscriber)
        where TEvent : IMatchEvent;

    /// <summary>
    /// Removes an event subscriber from the dispatcher.
    /// </summary>
    /// <typeparam name="TEvent">
    /// The handled event type.
    /// </typeparam>
    /// <param name="subscriber">
    /// The subscriber.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="subscriber"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// The dispatcher has been disposed.
    /// </exception>
    /// <exception cref="EngineException">
    /// No subscribers are registered for the specified event type.
    /// </exception>
    public void Unregister<TEvent>(IProducingSubscriber<TEvent> subscriber)
        where TEvent : IMatchEvent;
}
