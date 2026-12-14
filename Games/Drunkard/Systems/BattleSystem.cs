using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Models.ECS;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Drunkard.Systems;

/// <summary>
/// Compares each pair on the table and records its result.
/// </summary>
internal sealed class BattleSystem :
    ISystem,
    IProducingSubscriber<CardPlayedEvent>
{
    /// <inheritdoc/>
    public void OnEvent(
        CardPlayedEvent @event,
        IReadOnlyMatchState readOnlyGameState,
        IMatchEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        var entities = readOnlyGameState.Entities;
        var opponent = entities
            .Query<Player>()
            .WithComponent((PlayerRoleComponent x) => x.Role.HasFlag(PlayerRole.Participant))
            .Single(player => player.Id != @event.PlayerId);

        var opponentTable = entities
            .Query<Zone>()
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Slot)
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
            eventBusWriter.Write(new TurnEndedEvent(@event.MatchId, @event.PlayerId));

            return;
        }

        var openingCard = openingCards[^1];
        var openingRank = openingCard.Get<RankComponent>().Rank;

        var closingCard = closingCards[^1];
        var closingRank = closingCard.Get<RankComponent>().Rank;

        if (openingRank == closingRank)
        {
            eventBusWriter.Write(new BattleDisputedEvent(@event.MatchId, openingCard.Id, closingCard.Id));

            return;
        }

        var (winnerId, loserId) = openingRank > closingRank
            ? (opponent.Id, @event.PlayerId)
            : (@event.PlayerId, opponent.Id);

        eventBusWriter.Write(
            BattleResolvedEventFactory.Create(
                entities,
                @event.MatchId,
                openingCard.Id,
                closingCard.Id,
                winnerId,
                loserId));
    }
}
