using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Systems;

public sealed class HandRefillSystemTests
{
    [Theory(DisplayName = "Refills only empty hands at turn end.")]
    [InlineData(2, 12, 12, new[] { 10 })]
    [InlineData(2, 13, 13, new[] { 11 })]
    [InlineData(2, 12, 10, new int[] { })]
    [InlineData(2, 13, 11, new int[] { })]
    [InlineData(1, 12, 12, new[] { 10 })]
    [InlineData(2, 14, 14, new int[] { })]
    [Trait("Category", "Unit")]
    public void CanRefillHandsAtTurnEnd(
        int nextPlayerId,
        int newerCardZone,
        int olderCardZone,
        int[] refilledHandIds)
    {
        // Arrange
        var previousPlayer = new EntityId(1);
        var nextPlayer = new EntityId(nextPlayerId);
        var ended = new TurnEndedEvent(new(Guid.NewGuid()), previousPlayer);

        var previousOwner = new OwnerComponent(previousPlayer);
        var secondOwner = new OwnerComponent(new(2));
        var thirdOwner = new OwnerComponent(new(3));
        var hand = new ZoneRoleComponent(ZoneRole.Hand);
        var slot = new ZoneRoleComponent(ZoneRole.Slot);
        var discard = new TemplateComponent(SlotTemplates.Discard);

        Zone[] zones =
        [
            new(new(13), [slot, discard, secondOwner]),
            new(new(12), [slot, discard, previousOwner]),
            new(new(10), [hand, previousOwner]),
            new(new(11), [hand, secondOwner]),
            new(new(14), [slot, discard, thirdOwner]),
            new(new(15), [hand, thirdOwner])
        ];

        var newer = new Card(new(20), [new ZoneComponent(new(newerCardZone)), new PositionComponent(12)]);
        var older = new Card(new(21), [new ZoneComponent(new(olderCardZone)), new PositionComponent(4)]);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Zone>())
            .Returns(zones);
        entities.Setup(x => x.Query<Card>())
            .Returns([newer, older]);

        var turns = Mock.Of<IReadOnlyTurnAutomat>(x => x.ActivePlayer == nextPlayer, MockBehavior.Strict);
        var state = Mock.Of<IReadOnlyMatchState>(
            x => x.Entities == entities.Object && x.TurnAutomat == turns,
            MockBehavior.Strict);

        var refills = new List<HandRefilledEvent>();
        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<HandRefilledEvent>()))
            .Callback<IMatchEvent>(e => refills.Add((HandRefilledEvent)e));

        var system = new HandRefillSystem();

        var expected = refilledHandIds
            .Select(id => new HandRefilledEvent(
                ended.MatchId,
                new(id),
                [older.Id, newer.Id]))
            .ToArray();

        // Act
        system.OnEvent(ended, state, writer.Object);

        // Assert
        refills.Should().BeEquivalentTo(expected, options => options.WithStrictOrdering());
    }

    [Fact(DisplayName = "Moves discarded cards to hand in recorded order.")]
    [Trait("Category", "Unit")]
    public void CanApplyRefillInRecordedOrder()
    {
        // Arrange
        var player = new EntityId(1);
        var hand = TestEntityFactory.CreateZone(new(10), [new OwnerComponent(player)]);

        var discard = new ZoneComponent(new(12));
        var newer = TestEntityFactory.CreateCard(new(20), [discard, new PositionComponent(12)]);
        var oldest = TestEntityFactory.CreateCard(new(21), [discard, new PositionComponent(5)]);
        var middle = TestEntityFactory.CreateCard(new(22), [discard, new PositionComponent(8)]);
        var refill = new HandRefilledEvent(new(Guid.NewGuid()), hand.Id, [oldest.Id, newer.Id, middle.Id]);

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Get<Zone>(hand.Id))
            .Returns(hand);
        entities.Setup(x => x.Get<Card>(newer.Id))
            .Returns(newer);
        entities.Setup(x => x.Get<Card>(oldest.Id))
            .Returns(oldest);
        entities.Setup(x => x.Get<Card>(middle.Id))
            .Returns(middle);

        var state = Mock.Of<IMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var system = new HandRefillSystem();

        Card[] cardsInOrder = [oldest, newer, middle];

        // Act
        system.OnEvent(refill, state);
        var positions = cardsInOrder
            .Select(card => card.Get<PositionComponent>().Position)
            .ToArray();

        // Assert
        cardsInOrder.Should().OnlyContain(card => card.Get<ZoneComponent>().CurrentZoneId == hand.Id);
        cardsInOrder.Should().OnlyContain(card => card.Get<OwnerComponent>().CurrentOwnerId == player);
        positions.Should().Equal(0, 1, 2);
    }
}
