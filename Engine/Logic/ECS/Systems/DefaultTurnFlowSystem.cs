using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Models.ECS;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;

/// <summary>
/// Updates turn order and announces the next active player.
/// </summary>
public sealed class DefaultTurnFlowSystem :
    ISystem,
    IConsumingSubscriber<TurnFlowDefinedEvent>,
    IProducingSubscriber<TurnFlowDefinedEvent>,
    IConsumingSubscriber<TurnEndedEvent>,
    IProducingSubscriber<TurnEndedEvent>
{
    /// <inheritdoc/>
    public void OnEvent(TurnFlowDefinedEvent @event, IMatchState gameState)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(gameState);

        if (@event.IsCycled)
        {
            gameState.TurnAutomat.SetCycle(@event.InitialPlayerTurnsOrder);
        }
        else
        {
            gameState.TurnAutomat.SetNext(@event.InitialPlayerTurnsOrder);
        }
    }

    /// <inheritdoc/>
    public void OnEvent(
        TurnFlowDefinedEvent @event,
        IReadOnlyMatchState readOnlyGameState,
        IMatchEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        eventBusWriter.Write(
            new TurnStartedEvent(
                @event.MatchId,
                readOnlyGameState.TurnAutomat.ActivePlayer));
    }

    /// <inheritdoc/>
    public void OnEvent(TurnEndedEvent @event, IMatchState gameState)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(gameState);

        gameState.TurnAutomat.MoveNext();
    }

    /// <inheritdoc/>
    public void OnEvent(
        TurnEndedEvent @event,
        IReadOnlyMatchState readOnlyGameState,
        IMatchEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        eventBusWriter.Write(
            new TurnStartedEvent(
                @event.MatchId,
                readOnlyGameState.TurnAutomat.ActivePlayer));
    }
}