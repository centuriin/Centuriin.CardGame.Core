using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Systems;

public sealed class BattleAwardSystemTests
{
    [Fact(DisplayName = "Moves the entire battle bank to the occupied discard in play order.")]
    [Trait("Category", "Unit")]
    public void CanApplyBattleResultToEntireBank()
    {
        // Arrange
        var first = new EntityId(1);
        var second = new EntityId(2);
        var firstTable = new EntityId(10);
        var secondTable = new EntityId(11);

        var firstOwner = new OwnerComponent(first);
        var secondOwner = new OwnerComponent(second);
        var discard = TestEntityFactory.CreateZone(new(13), [secondOwner]);
        var discardZone = new ZoneComponent(discard.Id);
        var older = TestEntityFactory.CreateCard(new(20), [discardZone, new PositionComponent(3)]);
        var newer = TestEntityFactory.CreateCard(new(21), [discardZone, new PositionComponent(9)]);

        var firstTableZone = new ZoneComponent(firstTable);
        var secondTableZone = new ZoneComponent(secondTable);
        var firstOpening = TestEntityFactory.CreateCard(
            new(22),
            [firstTableZone, firstOwner, new PositionComponent(0)]);
        var firstClosing = TestEntityFactory.CreateCard(
            new(23),
            [secondTableZone, secondOwner, new PositionComponent(0)]);
        var opening = TestEntityFactory.CreateCard(
            new(24),
            [firstTableZone, firstOwner, new PositionComponent(1)]);
        var closing = TestEntityFactory.CreateCard(
            new(25),
            [secondTableZone, secondOwner, new PositionComponent(1)]);

        var battle = new BattleResolvedEvent(
            new(Guid.NewGuid()),
            opening.Id,
            closing.Id,
            second,
            first,
            discard.Id,
            FirstPosition: 10);

        var otherSlot = new EntityId(14);
        var otherCard = TestEntityFactory.CreateCard(
            new(26),
            [new ZoneComponent(otherSlot), firstOwner, new PositionComponent(0)]);

        EditableEntity<Card>[] cards = [newer, closing, otherCard, firstClosing, opening, older, firstOpening];

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Get<Zone>(discard.Id))
            .Returns(discard);
        entities.Setup(x => x.Get<Card>(It.IsAny<EntityId>()))
            .Returns((EntityId id) => cards.Single(card => card.Id == id));
        entities.Setup(x => x.Query<Card>())
            .Returns(cards);

        var state = Mock.Of<IMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var system = new BattleAwardSystem();

        // Act
        system.OnEvent(battle, state);
        var wonCards = cards
            .Where(card => card.Get<ZoneComponent>().CurrentZoneId == discard.Id)
            .OrderBy(card => card.Get<PositionComponent>().Position)
            .Select(card => (card.Id, card.Get<PositionComponent>().Position))
            .ToArray();

        // Assert
        wonCards.Should().Equal(
            (older.Id, 3),
            (newer.Id, 9),
            (firstOpening.Id, 10),
            (firstClosing.Id, 11),
            (opening.Id, 12),
            (closing.Id, 13));

        firstOpening.Get<OwnerComponent>().CurrentOwnerId.Should().Be(second);
        firstClosing.Get<OwnerComponent>().CurrentOwnerId.Should().Be(second);
        opening.Get<OwnerComponent>().CurrentOwnerId.Should().Be(second);
        closing.Get<OwnerComponent>().CurrentOwnerId.Should().Be(second);

        cards.Should().NotContain(card => card.Get<ZoneComponent>().CurrentZoneId == firstTable);
        cards.Should().NotContain(card => card.Get<ZoneComponent>().CurrentZoneId == secondTable);

        otherCard.Get<ZoneComponent>().CurrentZoneId.Should().Be(otherSlot);
        otherCard.Get<OwnerComponent>().CurrentOwnerId.Should().Be(first);
        otherCard.Get<PositionComponent>().Position.Should().Be(0);
    }
}
