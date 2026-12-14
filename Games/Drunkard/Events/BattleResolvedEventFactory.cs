using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;

namespace Centuriin.CardGame.Core.Drunkard.Events;

internal static class BattleResolvedEventFactory
{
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
