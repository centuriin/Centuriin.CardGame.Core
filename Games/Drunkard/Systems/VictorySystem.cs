using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Drunkard.Systems;

/// <summary>
/// Determines victory after a battle and applies final match outcomes.
/// </summary>
internal sealed class VictorySystem :
    ISystem,
    IProducingSubscriber<BattleResolvedEvent>,
    IConsumingSubscriber<GameWonEvent>,
    IConsumingSubscriber<GameDrawnEvent>
{
    /// <inheritdoc/>
    public void OnEvent(
        BattleResolvedEvent @event,
        IReadOnlyGameState readOnlyGameState,
        IGameEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        if (!readOnlyGameState.Entities.GetPlayableCards(@event.LoserId).Any())
        {
            eventBusWriter.Write(new GameWonEvent(@event.GameId, @event.WinnerId));

            return;
        }

        eventBusWriter.Write(
            new TurnEndedEvent(@event.GameId, readOnlyGameState.TurnAutomat.ActivePlayer));
    }

    /// <inheritdoc/>
    public void OnEvent(GameWonEvent @event, IGameState gameState)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(gameState);

        gameState.ChangeStatus(GameStatus.Finished);
    }

    /// <inheritdoc/>
    public void OnEvent(GameDrawnEvent @event, IGameState gameState)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(gameState);

        gameState.ChangeStatus(GameStatus.Finished);
    }
}
