using System.Collections.Immutable;

using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

internal sealed class TestGameStateBuilder
{
    private readonly List<EntityBase> _entities = [];

    public TestGameStateBuilder WithPlayer(EntityId playerId, PlayerRole role, PlayerId identifier)
    {
        _entities.Add(
            new Player(
                playerId,
                [new PlayerRoleComponent(role), new PlayerIdentifierComponent(identifier)]));

        return this;
    }

    public TestGameStateBuilder WithHand(EntityId zoneId, EntityId ownerId, ImmutableArray<TestCard> cards) =>
        WithZoneCards(zoneId, ownerId, ZoneRole.Hand, cards);

    public TestGameStateBuilder WithDeck(EntityId zoneId, ImmutableArray<TestCard> cards) =>
        WithZoneCards(zoneId, EntityId.Default, ZoneRole.Deck, cards);

    public TestGameStateBuilder WithSlot(
        EntityId zoneId,
        EntityId ownerId,
        TemplateId templateId)
    {
        _entities.Add(
            new Zone(
                zoneId,
                [
                    new ZoneRoleComponent(ZoneRole.Slot),
                    new TemplateComponent(templateId),
                    new OwnerComponent(ownerId)
                ]));

        return this;
    }

    public IReadOnlyEntitiesCollection BuildEntities() =>
        new EntitiesCollection(_entities);

    private TestGameStateBuilder WithZoneCards(
        EntityId zoneId,
        EntityId ownerId,
        ZoneRole role,
        ImmutableArray<TestCard> cards)
    {
        _entities.Add(
            new Zone(
                zoneId,
                [new ZoneRoleComponent(role), new OwnerComponent(ownerId)]));

        for (var position = 0; position < cards.Length; position++)
        {
            var card = cards[position];
            _entities.Add(
                new Card(
                    card.Id,
                    [
                        new ZoneComponent(zoneId),
                        new PositionComponent(position),
                        new RankComponent(card.Rank),
                        new OwnerComponent(ownerId)
                    ]));
        }

        return this;
    }
}
