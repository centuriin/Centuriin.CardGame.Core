using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Templates;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

internal sealed class TestGameStateBuilder
{
    private readonly List<EntityBase> _entities = [];

    public TestGameStateBuilder WithPlayer(EntityId playerId, PlayerRole role)
    {
        _entities.Add(new Player(playerId, [new PlayerRoleComponent(role)]));

        return this;
    }

    public TestGameStateBuilder WithZone(Zone zone)
    {
        _entities.Add(zone);

        return this;
    }

    public TestGameStateBuilder WithHand(EntityId zoneId, EntityId ownerId)
    {
        return WithZone(new Zone(zoneId, [
            new ZoneRoleComponent(ZoneRole.Hand),
            new OwnerComponent(ownerId)
        ]));
    }

    public TestGameStateBuilder WithSlot(EntityId zoneId, EntityId ownerId, TemplateId templateId)
    {
        return WithZone(new Zone(zoneId, [
            new ZoneRoleComponent(ZoneRole.Slot),
            new TemplateComponent(templateId),
            new OwnerComponent(ownerId)
        ]));
    }

    public TestGameStateBuilder WithCard(Card card)
    {
        _entities.Add(card);

        return this;
    }

    public TestGameStateBuilder WithCard(
        EntityId cardId,
        EntityId zoneId,
        int position,
        CardRank? rank = null)
    {
        List<ComponentBase> components = [
            new ZoneComponent(zoneId),
            new PositionComponent(position)
        ];

        if (rank is { } cardRank)
        {
            components.Add(new RankComponent(cardRank));
        }

        return WithCard(new Card(cardId, components));
    }

    public TestGameStateBuilder WithCards(IEnumerable<Card> cards)
    {
        _entities.AddRange(cards);

        return this;
    }

    public GameState Build()
    {
        var state = new GameState(new TurnAutomat());
        state.Entities.Add(_entities);

        return state;
    }
}
