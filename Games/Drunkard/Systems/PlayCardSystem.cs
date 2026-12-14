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

namespace Centuriin.CardGame.Core.Drunkard.Systems;

/// <summary>
/// Moves the hand's lowest-position card to the player's table.
/// </summary>
internal sealed class PlayCardSystem :
    ISystem,
    IProducingSubscriber<PlayCardEvent>,
    IConsumingSubscriber<CardPlayedEvent>
{
    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// The player or a required zone is missing or ambiguous, or the hand is empty.
    /// </exception>
    public void OnEvent(
        PlayCardEvent @event,
        IReadOnlyMatchState readOnlyGameState,
        IMatchEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        var entities = readOnlyGameState.Entities;

        var playerId = entities
            .Query<Player>()
            .WithComponent((PlayerIdentifierComponent x) => x.PlayerId == @event.PlayerId)
            .Single()
            .Id;

        var zones = entities.Query<Zone>();

        var table = zones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Slot)
            .WithComponent((TemplateComponent x) => x.TemplateId == SlotTemplates.Table)
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == playerId)
            .Single();

        var hand = zones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Hand)
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == playerId)
            .Single();

        var cards = entities.Query<Card>();
        var card = cards
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == hand.Id)
            .MinBy(card => card.Get<PositionComponent>().Position)
            ?? throw new InvalidOperationException("The player's hand must contain a card to play.");

        var position = cards.WithComponent((ZoneComponent x) => x.CurrentZoneId == table.Id).Count();

        eventBusWriter.Write(
            new CardPlayedEvent(
                @event.MatchId,
                playerId,
                card.Id,
                table.Id,
                position));
    }

    /// <inheritdoc/>
    public void OnEvent(CardPlayedEvent @event, IMatchState gameState)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(gameState);

        var table = gameState.Entities.Get<Zone>(@event.ZoneId);
        var ownerId = table.Get<OwnerComponent>().CurrentOwnerId;

        var card = gameState.Entities.Get<Card>(@event.CardId);
        card.Set(
            new OwnerComponent(ownerId),
            new ZoneComponent(table.Id),
            new PositionComponent(@event.Position));
    }
}
