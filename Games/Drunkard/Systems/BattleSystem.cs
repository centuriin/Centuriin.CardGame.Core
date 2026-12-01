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
/// Resolves each pair on the table and awards the accumulated cards in play order.
/// </summary>
internal sealed class BattleSystem :
    ISystem,
    IProducingSubscriber<CardPlayedEvent>,
    IConsumingSubscriber<BattleResolvedEvent>
{
    /// <inheritdoc/>
    public void OnEvent(
        CardPlayedEvent @event,
        IReadOnlyGameState readOnlyGameState,
        IGameEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        var entities = readOnlyGameState.Entities;
        var opponent = entities
            .Query<Player>()
            .WithComponent((PlayerRoleComponent x) => x.Role.HasFlag(PlayerRole.Participant))
            .Single(player => player.Id != @event.PlayerId);

        var zones = entities.Query<Zone>();
        var slots = zones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Slot);

        var opponentTable = slots
            .WithComponent((TemplateComponent x) => x.TemplateId == SlotTemplates.Table)
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == opponent.Id)
            .Single();

        var cards = entities.Query<Card>();

        var openingCards = cards
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == opponentTable.Id)
            .OrderBy(card => card.Get<PositionComponent>().Position)
            .ToArray();

        var closingCards = cards
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == @event.ZoneId)
            .OrderBy(card => card.Get<PositionComponent>().Position)
            .ToArray();

        if (openingCards.Length < closingCards.Length)
        {
            eventBusWriter.Write(
                new TurnEndedEvent(@event.GameId, @event.PlayerId));

            return;
        }

        var openingCard = openingCards[^1];
        var openingRank = openingCard.Get<RankComponent>().Rank;

        var closingCard = closingCards[^1];
        var closingRank = closingCard.Get<RankComponent>().Rank;

        var openingWins = openingRank > closingRank;
        if (openingRank == closingRank)
        {
            var openingCanPlay = HasCardsToPlay(entities, opponent.Id);
            var closingCanPlay = HasCardsToPlay(entities, @event.PlayerId);

            if (openingCanPlay && closingCanPlay)
            {
                eventBusWriter.Write(new TurnEndedEvent(@event.GameId, @event.PlayerId));

                return;
            }

            if (!openingCanPlay && !closingCanPlay)
            {
                eventBusWriter.Write(new GameDrawnEvent(@event.GameId));

                return;
            }

            openingWins = openingCanPlay;
        }

        var (winnerId, loserId) = openingWins
            ? (opponent.Id, @event.PlayerId)
            : (@event.PlayerId, opponent.Id);

        var discard = slots
            .WithComponent((TemplateComponent x) => x.TemplateId == SlotTemplates.Discard)
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == winnerId)
            .Single();

        var lastPosition = cards
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == discard.Id)
            .Select(card => card.Get<PositionComponent>().Position)
            .DefaultIfEmpty(-1)
            .Max();

        eventBusWriter.Write(
            new BattleResolvedEvent(
                @event.GameId,
                openingCard.Id,
                closingCard.Id,
                winnerId,
                loserId,
                discard.Id,
                lastPosition + 1));
    }

    /// <inheritdoc/>
    public void OnEvent(BattleResolvedEvent @event, IGameState gameState)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(gameState);

        var entities = gameState.Entities;
        var discard = entities.Get<Zone>(@event.DiscardId);
        var ownerId = discard.Get<OwnerComponent>().CurrentOwnerId;

        var openingTableId = entities
            .Get<Card>(@event.OpeningCardId)
            .Get<ZoneComponent>()
            .CurrentZoneId;

        var closingTableId = entities
            .Get<Card>(@event.ClosingCardId)
            .Get<ZoneComponent>()
            .CurrentZoneId;

        var awardedCards = entities
            .Query<Card>()
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == openingTableId || x.CurrentZoneId == closingTableId)
            .OrderBy(card => card.Get<PositionComponent>().Position)
            .ThenBy(card => card.Get<ZoneComponent>().CurrentZoneId != openingTableId)
            .ToArray();

        var position = @event.FirstPosition;

        foreach (var card in awardedCards)
        {
            card.Set(
                new OwnerComponent(ownerId),
                new ZoneComponent(discard.Id),
                new PositionComponent(position));

            position++;
        }
    }

    private static bool HasCardsToPlay(IReadOnlyEntitiesCollection entities, EntityId playerId)
    {
        var ownedZones = entities.Query<Zone>()
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == playerId);

        var hand = ownedZones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Hand)
            .Single();
        var discard = ownedZones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Slot)
            .WithComponent((TemplateComponent x) => x.TemplateId == SlotTemplates.Discard)
            .Single();

        return entities.Query<Card>()
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == hand.Id || x.CurrentZoneId == discard.Id)
            .Any();
    }
}
