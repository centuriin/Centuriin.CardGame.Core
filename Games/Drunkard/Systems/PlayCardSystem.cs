using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Drunkard.Systems;

/// <summary>
/// Plays the participant's top card and refills empty hands from discard.
/// </summary>
internal sealed class PlayCardSystem :
    ISystem,
    IProducingSubscriber<PlayCardEvent>,
    IProducingSubscriber<TurnEndedEvent>,
    IConsumingSubscriber<HandRefilledEvent>,
    IConsumingSubscriber<CardPlayedEvent>
{
    /// <inheritdoc/>
    public void OnEvent(
        PlayCardEvent @event,
        IReadOnlyGameState readOnlyGameState,
        IGameEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        var entities = readOnlyGameState.Entities;

        var playerId = entities.Query<Player>()
            .WithComponent((PlayerIdentifierComponent x) => x.PlayerId == @event.PlayerId)
            .Single()
            .Id;

        var zones = entities.Query<Zone>();

        var table = zones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Slot)
            .WithComponent((TemplateComponent x) => x.TemplateId == SlotTemplates.Table)
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == playerId)
            .Single();

        var hand = zones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Hand)
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == playerId)
            .Single();

        var cards = entities.Query<Card>();
        var cardId = cards
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == hand.Id)
            .MinBy(card => card.Get<PositionComponent>().Position)?.Id;

        if (cardId is null)
        {
            var discard = zones
                .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Slot)
                .WithComponent((TemplateComponent x) => x.TemplateId == SlotTemplates.Discard)
                .WithComponent((OwnerComponent x) => x.CurrentOwnerId == playerId)
                .Single();

            var refilledCards = cards
                .WithComponent((ZoneComponent x) => x.CurrentZoneId == discard.Id)
                .OrderBy(card => card.Get<PositionComponent>().Position)
                .Select(card => card.Id)
                .ToList();

            cardId = refilledCards.First();

            eventBusWriter.Write(
                new HandRefilledEvent(@event.GameId, hand.Id, refilledCards));
        }

        var position = cards.WithComponent((ZoneComponent x) => x.CurrentZoneId == table.Id).Count();

        eventBusWriter.Write(
            new CardPlayedEvent(
                @event.GameId,
                playerId,
                cardId.Value,
                table.Id,
                position));
    }

    /// <inheritdoc/>
    public void OnEvent(
        TurnEndedEvent @event,
        IReadOnlyGameState readOnlyGameState,
        IGameEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        RefillHand(@event.GameId, @event.PlayerId, readOnlyGameState, eventBusWriter);

        var nextPlayer = readOnlyGameState.TurnAutomat.ActivePlayer;
        if (nextPlayer != @event.PlayerId)
        {
            RefillHand(@event.GameId, nextPlayer, readOnlyGameState, eventBusWriter);
        }
    }

    private static void RefillHand(
        GameId gameId,
        EntityId playerId,
        IReadOnlyGameState readOnlyGameState,
        IGameEventBusWriter eventBusWriter)
    {
        var entities = readOnlyGameState.Entities;
        var ownedZones = entities.Query<Zone>()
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
            eventBusWriter.Write(
                new HandRefilledEvent(gameId, hand.Id, refilledCards));
        }
    }

    /// <inheritdoc/>
    public void OnEvent(HandRefilledEvent @event, IGameState gameState)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(gameState);

        var hand = gameState.Entities.Get<Zone>(@event.HandId);
        var ownerId = hand.Get<OwnerComponent>().CurrentOwnerId;

        var position = 0;

        foreach (var cardId in @event.CardIds)
        {
            var card = gameState.Entities.Get<Card>(cardId);

            PlaceCard(card, hand.Id, ownerId, position);
            position++;
        }
    }

    /// <inheritdoc/>
    public void OnEvent(CardPlayedEvent @event, IGameState gameState)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(gameState);

        var table = gameState.Entities.Get<Zone>(@event.ZoneId);
        var ownerId = table.Get<OwnerComponent>().CurrentOwnerId;
        var card = gameState.Entities.Get<Card>(@event.CardId);

        PlaceCard(card, table.Id, ownerId, @event.Position);
    }

    private static void PlaceCard(
        EditableEntity<Card> card,
        EntityId zoneId,
        EntityId ownerId,
        int position)
    {
        card.Set(
            new OwnerComponent(ownerId),
            new ZoneComponent(zoneId),
            new PositionComponent(position));
    }
}
