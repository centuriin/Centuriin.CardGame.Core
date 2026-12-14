using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

using Moq;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

internal static class TestEntityFactory
{
    public static EditableEntity<Card> CreateCard(EntityId id, IReadOnlyCollection<ComponentBase> components)
    {
        var template = new CardTemplate(new(1), components);
        var ids = Mock.Of<IEntityIdProvider>(x => x.GetNextId() == id, MockBehavior.Strict);

        return new CardFactory(ids).Create(template).Single();
    }

    public static EditableEntity<Zone> CreateZone(EntityId id, IReadOnlyCollection<ComponentBase> components)
    {
        var template = new ZoneTemplate(new(1), components, ZoneScope.PerPlayer);
        var ids = Mock.Of<IEntityIdProvider>(x => x.GetNextId() == id, MockBehavior.Strict);

        return new ZoneFactory(ids).Create(template).Single();
    }
}
