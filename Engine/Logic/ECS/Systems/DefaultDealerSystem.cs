using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Models.ECS;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;

/// <summary>
/// Produces initial deal events with position zero for zones requesting cards.
/// </summary>
/// <remarks>
/// For ordered hands, replace this system with a dealer that sets
/// <see cref="CardDealtEvent.Position"/> on each event.
/// </remarks>
public sealed class DefaultDealerSystem :
    ISystem,
    IProducingSubscriber<MatchStartedEvent>
{
    private readonly IRandomProvider _randomProvider;

    /// <summary>
    /// Creates a <see cref="DefaultDealerSystem"/>.
    /// </summary>
    /// <param name="randomProvider">
    /// The random provider used to shuffle the cards before dealing.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="randomProvider"/> is <see langword="null"/>.
    /// </exception>
    public DefaultDealerSystem(IRandomProvider randomProvider)
    {
        ArgumentNullException.ThrowIfNull(randomProvider);
        _randomProvider = randomProvider;
    }

    /// <inheritdoc/>
    public void OnEvent(
        MatchStartedEvent @event,
        IReadOnlyMatchState readOnlyGameState,
        IMatchEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        var playersDecks = readOnlyGameState.Entities
            .Query<Card>()
            .ToLookup(
                k => k.Get<OwnerComponent>().CurrentOwnerId,
                v => v.Id)
            .ToDictionary(
                k => k.Key,
                v => new Queue<EntityId>(_randomProvider.Shuffle(v)));

        foreach (var zone in readOnlyGameState.Entities
            .Query<Zone>()
            .WithComponent<Zone, HasPrimaryCards>())
        {
            var cardCount = zone.Get<HasPrimaryCards>().Count;
            var zoneOwner = zone.Get<OwnerComponent>().CurrentOwnerId;

            var deckQueue = playersDecks.ContainsKey(zoneOwner)
                ? playersDecks[zoneOwner]
                : playersDecks[EntityId.Default];

            for (var i = 0; i < cardCount; i++)
            {
                var pickedCardId = deckQueue.Dequeue();

                var childEvent = new CardDealtEvent(
                    @event.MatchId,
                    pickedCardId,
                    zone.Id);

                eventBusWriter.Write(childEvent);
            }
        }
    }
}
