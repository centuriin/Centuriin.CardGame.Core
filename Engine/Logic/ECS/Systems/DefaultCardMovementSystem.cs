using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Models.ECS;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;

/// <summary>
/// Moves a dealt card to the destination zone and assigns the zone's owner.
/// </summary>
/// <remarks>
/// Creates or replaces the card's position with <see cref="CardDealtEvent.Position"/>,
/// including zero.
/// </remarks>
public sealed class DefaultCardMovementSystem :
    ISystem,
    IConsumingSubscriber<CardDealtEvent>
{
    /// <inheritdoc/>
    public void OnEvent(CardDealtEvent @event, IMatchState gameState)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(gameState);

        var zone = gameState.Entities.Get<Zone>(@event.NewZoneId);
        var newOwnerId = zone.Get<OwnerComponent>().CurrentOwnerId;

        var card = gameState.Entities.Get<Card>(@event.CardId);

        card.Set(
            new OwnerComponent(newOwnerId),
            new ZoneComponent(zone.Id),
            new PositionComponent(@event.Position));
    }
}
