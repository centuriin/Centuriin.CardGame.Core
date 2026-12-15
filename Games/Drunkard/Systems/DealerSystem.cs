using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Models.ECS;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Drunkard.Systems;

/// <summary>
/// Deals the shared deck to the Drunkard participants.
/// </summary>
internal sealed class DealerSystem :
    ISystem,
    IProducingSubscriber<MatchStartedEvent>
{
    private readonly IRandomProvider _randomProvider;

    /// <summary>
    /// Creates a <see cref="DealerSystem"/>.
    /// </summary>
    /// <param name="randomProvider">
    /// The random provider used to shuffle the cards before dealing.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="randomProvider"/> is <see langword="null"/>.
    /// </exception>
    public DealerSystem(IRandomProvider randomProvider)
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

        var entities = readOnlyGameState.Entities;
        var hands = entities
            .Query<Player>()
            .WithComponent((PlayerRoleComponent x) => x.Role.HasFlag(PlayerRole.Participant))
            .Select(player => entities
                .Query<Zone>()
                .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Hand)
                .WithComponent((OwnerComponent x) => x.CurrentOwnerId == player.Id)
                .Single());

        var nextDeals = new Queue<(EntityId ZoneId, int Position)>(
            hands.Select(hand => (hand.Id, 0)));

        var deck = entities
            .Query<Zone>()
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Deck)
            .Single();

        var shuffledCards = _randomProvider
            .Shuffle(entities
                .Query<Card>()
                .WithComponent((ZoneComponent x) => x.CurrentZoneId == deck.Id)
                .Select(card => card.Id));

        foreach (var cardId in shuffledCards)
        {
            var (zoneId, position) = nextDeals.Dequeue();

            var dealt = new CardDealtEvent(
                @event.MatchId,
                cardId,
                zoneId,
                position);

            eventBusWriter.Write(dealt);
            nextDeals.Enqueue((zoneId, position + 1));
        }
    }
}
