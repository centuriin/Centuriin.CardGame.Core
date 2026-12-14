using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.Events;

/// <summary>
/// Applies domain events and coordinates the production of successor events.
/// </summary>
public sealed class MatchEventCoordinator : IMatchEventProducer, IMatchEventApplier
{
    private readonly IMatchEventBus _eventBus;
    private readonly IProducingSubscriberDispatcher _producingDispatcher;
    private readonly IConsumingSubscriberDispatcher _consumingSubscriberDispatcher;

    /// <summary>
    /// Creates a <see cref="MatchEventCoordinator"/>.
    /// </summary>
    /// <param name="eventBus">
    /// The queue used to read and write domain events.
    /// </param>
    /// <param name="producingDispatcher">
    /// The dispatcher used to invoke event-producing subscribers.
    /// </param>
    /// <param name="consumingSubscriberDispatcher">
    /// The dispatcher used to invoke state-changing subscribers.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="eventBus"/>, <paramref name="producingDispatcher"/>, or
    /// <paramref name="consumingSubscriberDispatcher"/> is <see langword="null"/>.
    /// </exception>
    public MatchEventCoordinator(
        IMatchEventBus eventBus,
        IProducingSubscriberDispatcher producingDispatcher,
        IConsumingSubscriberDispatcher consumingSubscriberDispatcher)
    {
        ArgumentNullException.ThrowIfNull(eventBus);
        _eventBus = eventBus;

        ArgumentNullException.ThrowIfNull(producingDispatcher);
        _producingDispatcher = producingDispatcher;

        ArgumentNullException.ThrowIfNull(consumingSubscriberDispatcher);
        _consumingSubscriberDispatcher = consumingSubscriberDispatcher;
    }

    /// <inheritdoc/>
    public void Apply(IMatchEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);

        _consumingSubscriberDispatcher.Publish(@event);
    }

    /// <inheritdoc/>
    public IReadOnlyList<IMatchEvent> Produce(IMatchEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);

        var applied = new List<IMatchEvent>();

        do
        {
            _consumingSubscriberDispatcher.Publish(@event);
            _producingDispatcher.Publish(@event);

            applied.Add(@event);
        }
        while (_eventBus.TryRead(out @event));

        return applied;
    }
}
