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
/// Awards both table cards to the winner in the order they were played.
/// </summary>
internal sealed class BattleSystem :
    ISystem,
    IProducingSubscriber<CardPlayedEvent>,
    IConsumingSubscriber<BattleResolvedEvent>
{
    private readonly Random _random;

    public BattleSystem(Random? random = null)
    {
        _random = random ?? Random.Shared;
    }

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

        var slots = entities
            .Query<Zone>()
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Slot);

        var opponentTable = slots
            .WithComponent((TemplateComponent x) => x.TemplateId == SlotTemplates.Table)
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == opponent.Id)
            .Single();

        var cards = entities.Query<Card>();

        var openingCard = cards
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == opponentTable.Id)
            .SingleOrDefault();

        if (openingCard is null)
        {
            eventBusWriter.Write(
                new TurnEndedEvent(@event.GameId, @event.PlayerId));

            return;
        }

        var closingCard = entities.Get<Card>(@event.CardId);
        var openingRank = openingCard.Get<RankComponent>().Rank;
        var closingRank = closingCard.Get<RankComponent>().Rank;

        var openingWins = openingRank == closingRank
            ? _random.Next(2) == 0
            : openingRank > closingRank;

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

        var discard = gameState.Entities.Get<Zone>(@event.DiscardId);
        var ownerId = discard.Get<OwnerComponent>().CurrentOwnerId;

        EntityId[] awardedCards = [@event.OpeningCardId, @event.ClosingCardId];
        var position = @event.FirstPosition;

        foreach (var cardId in awardedCards)
        {
            var card = gameState.Entities.Get<Card>(cardId);

            card.Set(
                new OwnerComponent(ownerId),
                new ZoneComponent(discard.Id),
                new PositionComponent(position));

            position++;
        }
    }
}
