using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Drunkard.Systems;

/// <summary>
/// Refills outgoing and incoming players' empty hands from discard.
/// </summary>
internal sealed class HandRefillSystem :
    ISystem,
    IProducingSubscriber<TurnEndedEvent>,
    IConsumingSubscriber<HandRefilledEvent>
{
    /// <inheritdoc/>
    public void OnEvent(
        TurnEndedEvent @event,
        IReadOnlyMatchState readOnlyGameState,
        IMatchEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        RefillHand(@event.MatchId, @event.PlayerId, readOnlyGameState, eventBusWriter);

        var nextPlayer = readOnlyGameState.TurnAutomat.ActivePlayer;
        if (nextPlayer != @event.PlayerId)
        {
            RefillHand(@event.MatchId, nextPlayer, readOnlyGameState, eventBusWriter);
        }
    }

    /// <inheritdoc/>
    public void OnEvent(HandRefilledEvent @event, IMatchState gameState)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(gameState);

        var hand = gameState.Entities.Get<Zone>(@event.HandId);
        var ownerId = hand.Get<OwnerComponent>().CurrentOwnerId;

        var position = 0;

        foreach (var cardId in @event.CardIds)
        {
            var card = gameState.Entities.Get<Card>(cardId);

            card.Set(
                new OwnerComponent(ownerId),
                new ZoneComponent(hand.Id),
                new PositionComponent(position));

            position++;
        }
    }

    private static void RefillHand(
        MatchId matchId,
        EntityId playerId,
        IReadOnlyMatchState readOnlyGameState,
        IMatchEventBusWriter eventBusWriter)
    {
        var entities = readOnlyGameState.Entities;
        var ownedZones = entities
            .Query<Zone>()
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == playerId);

        var hand = ownedZones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Hand)
            .Single();

        var cards = entities.Query<Card>();
        if (cards.WithComponent((ZoneComponent x) => x.CurrentZoneId == hand.Id).Any())
        {
            return;
        }

        var discard = ownedZones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Slot)
            .WithComponent((TemplateComponent x) => x.TemplateId == SlotTemplates.Discard)
            .Single();

        var refilledCards = cards
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == discard.Id)
            .OrderBy(card => card.Get<PositionComponent>().Position)
            .Select(card => card.Id)
            .ToList();

        if (refilledCards.Count > 0)
        {
            eventBusWriter.Write(new HandRefilledEvent(matchId, hand.Id, refilledCards));
        }
    }
}
