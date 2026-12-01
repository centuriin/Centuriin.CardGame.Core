using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;

namespace Centuriin.CardGame.Core.Drunkard.Systems;

internal static class PlayableCardQueryExtensions
{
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
