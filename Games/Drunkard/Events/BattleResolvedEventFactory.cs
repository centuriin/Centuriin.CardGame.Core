using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;

namespace Centuriin.CardGame.Core.Drunkard.Events;

/// <summary>
/// Builds decisive battle events using the current discard state.
/// </summary>
internal static class BattleResolvedEventFactory
{
    /// <summary>
    /// Finds where to append cards to the winner's discard.
    /// </summary>
    /// <param name="entities">
    /// The live entities used to find the discard and its cards.
    /// </param>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="openingCardId">
    /// The first card in the decisive pair.
    /// </param>
    /// <param name="closingCardId">
    /// The second card in the decisive pair.
    /// </param>
    /// <param name="winnerId">
    /// The entity identifier of the winning player.
    /// </param>
    /// <param name="loserId">
    /// The entity identifier of the losing player.
    /// </param>
    /// <returns>
    /// The resolved battle event with the discard zone and starting position.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The winner has no discard zone or has multiple discard zones.
    /// </exception>
    internal static BattleResolvedEvent Create(
        IReadOnlyEntitiesCollection entities,
        MatchId matchId,
        EntityId openingCardId,
        EntityId closingCardId,
        EntityId winnerId,
        EntityId loserId)
    {
        var discard = entities
            .Query<Zone>()
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Slot)
            .WithComponent((TemplateComponent x) => x.TemplateId == SlotTemplates.Discard)
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == winnerId)
            .Single();

        var lastPosition = entities
            .Query<Card>()
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == discard.Id)
            .Select(card => card.Get<PositionComponent>().Position)
            .DefaultIfEmpty(-1)
            .Max();

        return new BattleResolvedEvent(
            matchId,
            openingCardId,
            closingCardId,
            winnerId,
            loserId,
            discard.Id,
            lastPosition + 1);
    }
}
