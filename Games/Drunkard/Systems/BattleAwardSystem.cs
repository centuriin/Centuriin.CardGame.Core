using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Drunkard.Systems;

/// <summary>
/// Moves the accumulated battle cards to the winner's discard in play order.
/// </summary>
internal sealed class BattleAwardSystem : 
    ISystem, 
    IConsumingSubscriber<BattleResolvedEvent>
{
    /// <inheritdoc/>
    public void OnEvent(BattleResolvedEvent @event, IMatchState gameState)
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
}
