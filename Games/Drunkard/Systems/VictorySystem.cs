using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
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

        var entities = readOnlyGameState.Entities;
        var zones = entities.Query<Zone>();

        var hand = zones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Hand)
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == @event.LoserId)
            .Single();

        var discard = zones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Slot)
            .WithComponent((TemplateComponent x) => x.TemplateId == SlotTemplates.Discard)
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == @event.LoserId)
            .Single();

        var hasCards = entities
            .Query<Card>()
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == hand.Id || x.CurrentZoneId == discard.Id)
            .Any();

        if (!hasCards)
        {
            eventBusWriter.Write(
                new GameWonEvent(@event.GameId, @event.WinnerId));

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
