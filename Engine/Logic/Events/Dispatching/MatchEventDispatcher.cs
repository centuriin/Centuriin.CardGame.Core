using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;

/// <summary>
/// Dispatches domain events to consumers and producers.
/// </summary>
public sealed class MatchEventDispatcher :
    IProducingSubscriberDispatcher,
    IConsumingSubscriberDispatcher
{
    private bool _disposed;

    private readonly OrderedDictionary<Type, IProducingSubscriberGroup> _producingSubscribers = [];
    private readonly OrderedDictionary<Type, IConsumingSubscriberGroup> _consumingSubscribers = [];

    private readonly IMatchState _gameState;
    private readonly IMatchEventBusWriter _eventBusWriter;
    private readonly ICoreLogger<MatchEventDispatcher> _logger;

    /// <summary>
    /// Creates a <see cref="MatchEventDispatcher"/>.
    /// </summary>
    /// <param name="gameState">
    /// The match state.
    /// </param>
    /// <param name="eventBusWriter">
    /// The queue writer for successor events.
    /// </param>
    /// <param name="logger">
    /// The diagnostic logger.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="gameState"/>, <paramref name="eventBusWriter"/>, or
    /// <paramref name="logger"/> is <see langword="null"/>.
    /// </exception>
    public MatchEventDispatcher(
        IMatchState gameState,
        IMatchEventBusWriter eventBusWriter,
        ICoreLogger<MatchEventDispatcher> logger)
    {
        ArgumentNullException.ThrowIfNull(gameState);
        _gameState = gameState;

        ArgumentNullException.ThrowIfNull(eventBusWriter);
        _eventBusWriter = eventBusWriter;

        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc/>
    public void Register<TEvent>(IProducingSubscriber<TEvent> subscriber)
        where TEvent : IMatchEvent
    {
        ArgumentNullException.ThrowIfNull(subscriber);

        ObjectDisposedException.ThrowIf(_disposed, this);

        var eventType = typeof(TEvent);

        if (_producingSubscribers.TryGetValue(eventType, out var subscribersGroup))
        {
            var group = (ProducingSubscribersGroup<TEvent>)subscribersGroup;
            group.Subscribers.Add(subscriber);
        }
        else
        {
            var group = new ProducingSubscribersGroup<TEvent> { Logger = _logger };
            group.Subscribers.Add(subscriber);

            _producingSubscribers[eventType] = group;
        }
    }

    /// <inheritdoc/>
    public void Register<TEvent>(IConsumingSubscriber<TEvent> subscriber)
        where TEvent : IMatchEvent
    {
        ArgumentNullException.ThrowIfNull(subscriber);

        ObjectDisposedException.ThrowIf(_disposed, this);

        var eventType = typeof(TEvent);

        if (_consumingSubscribers.TryGetValue(eventType, out var subscribersGroup))
        {
            var group = (ConsumingSubscribersGroup<TEvent>)subscribersGroup;
            group.Subscribers.Add(subscriber);
        }
        else
        {
            var group = new ConsumingSubscribersGroup<TEvent> { Logger = _logger };
            group.Subscribers.Add(subscriber);

            _consumingSubscribers[eventType] = group;
        }
    }

    /// <inheritdoc/>
    public void Unregister<TEvent>(IProducingSubscriber<TEvent> subscriber)
        where TEvent : IMatchEvent
    {
        ArgumentNullException.ThrowIfNull(subscriber);

        ObjectDisposedException.ThrowIf(_disposed, this);

        var eventType = typeof(TEvent);

        if (!_producingSubscribers.TryGetValue(eventType, out var subscribersGroup))
        {
            throw new EngineException(
                $"No subscribers for {eventType.Name} event type.");
        }

        var group = (ProducingSubscribersGroup<TEvent>)subscribersGroup;
        group.Subscribers.Remove(subscriber);

        if (group.Subscribers.Count == 0)
        {
            _producingSubscribers.Remove(eventType);
        }
    }

    /// <inheritdoc/>
    public void Unregister<TEvent>(IConsumingSubscriber<TEvent> subscriber)
        where TEvent : IMatchEvent
    {
        ArgumentNullException.ThrowIfNull(subscriber);

        ObjectDisposedException.ThrowIf(_disposed, this);

        var eventType = typeof(TEvent);

        if (!_consumingSubscribers.TryGetValue(eventType, out var subscribersGroup))
        {
            throw new EngineException(
                $"No subscribers for {eventType.Name} event type.");
        }

        var group = (ConsumingSubscribersGroup<TEvent>)subscribersGroup;
        group.Subscribers.Remove(subscriber);

        if (group.Subscribers.Count == 0)
        {
            _consumingSubscribers.Remove(eventType);
        }
    }

    /// <inheritdoc/>
    void IProducingSubscriberDispatcher.Publish(IMatchEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);

        ObjectDisposedException.ThrowIf(_disposed, this);

        var actualType = @event.GetType();

        var groups = _producingSubscribers
            .Where(x => x.Key.IsAssignableFrom(actualType))
            .Select(x => x.Value);

        foreach (var group in groups)
        {
            group.Deliver(@event, _gameState, _eventBusWriter);
        }
    }

    /// <inheritdoc/>
    void IConsumingSubscriberDispatcher.Publish(IMatchEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);

        ObjectDisposedException.ThrowIf(_disposed, this);

        var actualType = @event.GetType();

        var groups = _consumingSubscribers
            .Where(x => x.Key.IsAssignableFrom(actualType))
            .Select(x => x.Value);

        foreach (var group in groups)
        {
            group.Deliver(@event, _gameState);
        }
    }

    /// <summary>
    /// Clears event subscriptions and prevents further use of the dispatcher.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _producingSubscribers.Clear();
        _consumingSubscribers.Clear();

        _disposed = true;
    }

    /// <summary>
    /// Delivers an event to a group of event-producing subscribers.
    /// </summary>
    private interface IProducingSubscriberGroup
    {
        /// <summary>
        /// Delivers the event to this group's subscribers in registration order.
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
        public void Deliver(
            IMatchEvent @event,
            IReadOnlyMatchState readOnlyGameState,
            IMatchEventBusWriter eventBusWriter);
    }

    /// <summary>
    /// Delivers an event to a group of state-changing subscribers.
    /// </summary>
    private interface IConsumingSubscriberGroup
    {
        /// <summary>
        /// Delivers the event to this group's subscribers in registration order.
        /// </summary>
        /// <param name="event">
        /// The event to process.
        /// </param>
        /// <param name="readOnlyGameState">
        /// The read-only match state.
        /// </param>
        public void Deliver(
            IMatchEvent @event,
            IMatchState readOnlyGameState);
    }

    /// <summary>
    /// Stores and invokes event-producing subscribers for an event type.
    /// </summary>
    /// <typeparam name="TEvent">
    /// The handled event type.
    /// </typeparam>
    private sealed class ProducingSubscribersGroup<TEvent> : IProducingSubscriberGroup
        where TEvent : IMatchEvent
    {
        /// <summary>
        /// Gets the logger used when delivering events.
        /// </summary>
        public required ICoreLogger Logger { get; init; }

        /// <summary>
        /// Gets the subscribers in delivery order.
        /// </summary>
        public List<IProducingSubscriber<TEvent>> Subscribers { get; } = [];

        /// <inheritdoc/>
        public void Deliver(
            IMatchEvent @event,
            IReadOnlyMatchState readOnlyState,
            IMatchEventBusWriter eventBusWriter)
        {
            foreach (var subscriber in Subscribers)
            {
                if (Logger.IsEnabled(LogLevel.Debug))
                {
                    Logger.LogDebug(
                        "System {SystemType} reacts on event {EventType}",
                        subscriber.GetType().Name,
                        @event.GetType().Name);
                }

                try
                {
                    subscriber.OnEvent((TEvent)@event, readOnlyState, eventBusWriter);
                }
                catch (InvalidOperationException ex)
                {
                    throw new EngineException(
                        $"System {subscriber.GetType().Name} failed while producing" +
                        $" events for {@event.GetType().Name}.",
                        ex);
                }
            }
        }
    }

    /// <summary>
    /// Stores and invokes state-changing subscribers for an event type.
    /// </summary>
    /// <typeparam name="TEvent">
    /// The handled event type.
    /// </typeparam>
    private sealed class ConsumingSubscribersGroup<TEvent> : IConsumingSubscriberGroup
        where TEvent : IMatchEvent
    {
        /// <summary>
        /// Gets the logger used when delivering events.
        /// </summary>
        public required ICoreLogger Logger { get; init; }

        /// <summary>
        /// Gets the subscribers in delivery order.
        /// </summary>
        public List<IConsumingSubscriber<TEvent>> Subscribers { get; } = [];

        /// <inheritdoc/>
        public void Deliver(IMatchEvent @event, IMatchState state)
        {
            foreach (var subscriber in Subscribers)
            {
                if (Logger.IsEnabled(LogLevel.Debug))
                {
                    Logger.LogDebug(
                        "System {SystemType} applies {EventType}",
                        subscriber.GetType().Name,
                        @event.GetType().Name);
                }

                try
                {
                    subscriber.OnEvent((TEvent)@event, state);
                }
                catch (InvalidOperationException ex)
                {
                    throw new EngineException(
                        $"System {subscriber.GetType().Name} failed while applying" +
                        $" {@event.GetType().Name}.",
                        ex);
                }
            }
        }
    }
}
