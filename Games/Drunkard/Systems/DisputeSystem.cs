using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Models.ECS;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Drunkard.Systems;

/// <summary>
/// Determines whether a tied battle continues or ends the match.
/// </summary>
internal sealed class DisputeSystem :
    ISystem,
    IProducingSubscriber<BattleDisputedEvent>
{
    /// <inheritdoc/>
    public void OnEvent(
        BattleDisputedEvent @event,
        IReadOnlyMatchState readOnlyGameState,
        IMatchEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        var entities = readOnlyGameState.Entities;
        var openingCard = entities.Get<Card>(@event.OpeningCardId);
        var openingPlayerId = openingCard.Get<OwnerComponent>().CurrentOwnerId;

        var closingCard = entities.Get<Card>(@event.ClosingCardId);
        var closingPlayerId = closingCard.Get<OwnerComponent>().CurrentOwnerId;

        var openingCanPlay = entities.GetPlayableCards(openingPlayerId).Any();
        var closingCanPlay = entities.GetPlayableCards(closingPlayerId).Any();

        if (openingCanPlay && closingCanPlay)
        {
            eventBusWriter.Write(new TurnEndedEvent(@event.MatchId, closingPlayerId));

            return;
        }

        if (!openingCanPlay && !closingCanPlay)
        {
            eventBusWriter.Write(new MatchDrawnEvent(@event.MatchId));

            return;
        }

        var (winnerId, loserId) = openingCanPlay
            ? (openingPlayerId, closingPlayerId)
            : (closingPlayerId, openingPlayerId);

        eventBusWriter.Write(
            BattleResolvedEventFactory.Create(
                entities,
                @event.MatchId,
                @event.OpeningCardId,
                @event.ClosingCardId,
                winnerId,
                loserId));
    }
}
