using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Drunkard.Systems;

/// <summary>
/// Determines victory after a battle and applies final match outcomes.
/// </summary>
internal sealed class VictorySystem :
    ISystem,
    IProducingSubscriber<BattleResolvedEvent>,
    IConsumingSubscriber<MatchWonEvent>,
    IConsumingSubscriber<MatchDrawnEvent>
{
    /// <inheritdoc/>
    public void OnEvent(
        BattleResolvedEvent @event,
        IReadOnlyMatchState readOnlyGameState,
        IMatchEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        if (!readOnlyGameState.Entities.GetPlayableCards(@event.LoserId).Any())
        {
            eventBusWriter.Write(new MatchWonEvent(@event.MatchId, @event.WinnerId));

            return;
        }

        eventBusWriter.Write(
            new TurnEndedEvent(@event.MatchId, readOnlyGameState.TurnAutomat.ActivePlayer));
    }

    /// <inheritdoc/>
    public void OnEvent(MatchWonEvent @event, IMatchState gameState)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(gameState);

        gameState.ChangeStatus(MatchStatus.Finished);
    }

    /// <inheritdoc/>
    public void OnEvent(MatchDrawnEvent @event, IMatchState gameState)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(gameState);

        gameState.ChangeStatus(MatchStatus.Finished);
    }
}
