using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;

namespace Centuriin.CardGame.Core.Drunkard.Systems;

/// <summary>
/// Finds cards available from hand or discard.
/// </summary>
internal static class PlayableCardQueryExtensions
{
    /// <summary>
    /// Finds cards in the player's hand or discard zone.
    /// </summary>
    /// <param name="entities">
    /// The live entities used to find the player's zones and cards.
    /// </param>
    /// <param name="playerId">
    /// The entity identifier of the player.
    /// </param>
    /// <returns>
    /// The cards currently in the hand or discard.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The player does not have exactly one hand and one discard zone.
    /// </exception>
    internal static IEnumerable<Card> GetPlayableCards(this IReadOnlyEntitiesCollection entities, EntityId playerId)
    {
        var ownedZones = entities
            .Query<Zone>()
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == playerId);

        var hand = ownedZones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Hand)
            .Single();

        var discard = ownedZones
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Slot)
            .WithComponent((TemplateComponent x) => x.TemplateId == SlotTemplates.Discard)
            .Single();

        return entities
            .Query<Card>()
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == hand.Id || x.CurrentZoneId == discard.Id);
    }
}
