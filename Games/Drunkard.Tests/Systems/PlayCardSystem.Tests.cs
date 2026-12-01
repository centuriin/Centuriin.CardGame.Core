using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Systems;

public sealed class PlayCardSystemTests
{
    [Theory(DisplayName = "Plays the actor's top card to their table.")]
    [InlineData(1, 21, 12, 1)]
    [InlineData(2, 23, 13, 0)]
    [Trait("Category", "Unit")]
    public void CanPlayTopCard(int playerId, int topCardId, int tableId, int position)
    {
        // Arrange
        var first = new EntityId(1);
        var second = new EntityId(2);

        var firstActor = new PlayerIdentifierComponent(new(Guid.NewGuid()));
        var secondActor = new PlayerIdentifierComponent(new(Guid.NewGuid()));
        
        var actor = playerId == first.Value 
            ? firstActor.PlayerId 
            : secondActor.PlayerId;
        
        var play = new PlayCardEvent(new(Guid.NewGuid()), actor);

        Player[] players = 
        [
            new(first, [firstActor]),
            new(second, [secondActor])
        ];

        var firstOwner = new OwnerComponent(first);
        var secondOwner = new OwnerComponent(second);
        var hand = new ZoneRoleComponent(ZoneRole.Hand);
        var slot = new ZoneRoleComponent(ZoneRole.Slot);
        var table = new TemplateComponent(SlotTemplates.Table);

        var firstHand = new Zone(new(10), [hand, firstOwner]);
        var secondHand = new Zone(new(11), [hand, secondOwner]);
        var firstTable = new Zone(new(12), [slot, table, firstOwner]);
        var secondTable = new Zone(new(13), [slot, table, secondOwner]);

        var firstHandZone = new ZoneComponent(firstHand.Id);
        var secondHandZone = new ZoneComponent(secondHand.Id);
        Card[] cards = 
        [
            new(new(20), [firstHandZone, new PositionComponent(7)]),
            new(new(21), [firstHandZone, new PositionComponent(3)]),
            new(new(22), [secondHandZone, new PositionComponent(6)]),
            new(new(23), [secondHandZone, new PositionComponent(0)]),
            new(new(24), [new ZoneComponent(firstTable.Id), new PositionComponent(0)])
        ];

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns(players);
        entities.Setup(x => x.Query<Zone>())
            .Returns([secondTable, firstHand, firstTable, secondHand]);
        entities.Setup(x => x.Query<Card>())
            .Returns(cards);

        var state = Mock.Of<IReadOnlyGameState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(play, state, writer.Object);

        // Assert
        events.Should().Equal(new CardPlayedEvent(play.GameId, new(playerId), new(topCardId), new(tableId), position));
    }

    [Fact(DisplayName = "Plays the last card in hand.")]
    [Trait("Category", "Unit")]
    public void CanPlayLastCard()
    {
        // Arrange
        var play = new PlayCardEvent(new(Guid.NewGuid()), new(Guid.NewGuid()));
        var player = new Player(new(1), [new PlayerIdentifierComponent(play.PlayerId)]);

        var owner = new OwnerComponent(player.Id);
        var hand = new Zone(
            new(10), 
            [new ZoneRoleComponent(ZoneRole.Hand), owner]);
        var table = new Zone(
            new(11), 
            [
                new ZoneRoleComponent(ZoneRole.Slot), 
                new TemplateComponent(SlotTemplates.Table), owner
            ]);

        var card = new Card(new(20), [new ZoneComponent(hand.Id), new PositionComponent(2)]);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([player]);
        entities.Setup(x => x.Query<Zone>())
            .Returns([table, hand]);
        entities.Setup(x => x.Query<Card>())
            .Returns([card]);

        var state = Mock.Of<IReadOnlyGameState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(play, state, writer.Object);

        // Assert
        events.Should().Equal(new CardPlayedEvent(play.GameId, player.Id, card.Id, table.Id));
    }

    [Fact(DisplayName = "Refills the hand before playing the oldest discard.")]
    [Trait("Category", "Unit")]
    public void CanQueueRefillBeforePlayingFirstDiscard()
    {
        // Arrange
        var play = new PlayCardEvent(new(Guid.NewGuid()), new(Guid.NewGuid()));
        var player = new Player(new(1), [new PlayerIdentifierComponent(play.PlayerId)]);

        var owner = new OwnerComponent(player.Id);
        var slot = new ZoneRoleComponent(ZoneRole.Slot);
        var discardTemplate = new TemplateComponent(SlotTemplates.Discard);

        var hand = new Zone(new(10), [new ZoneRoleComponent(ZoneRole.Hand), owner]);
        var table = new Zone(new(11), [slot, new TemplateComponent(SlotTemplates.Table), owner]);
        var discard = new Zone(new(12), [slot, discardTemplate, owner]);
        var otherDiscard = new Zone(new(13), [slot, discardTemplate, new OwnerComponent(new(2))]);

        var discardZone = new ZoneComponent(discard.Id);
        var newer = new Card(new(20), [discardZone, new PositionComponent(12)]);
        var oldest = new Card(new(21), [discardZone, new PositionComponent(4)]);
        var middle = new Card(new(22), [discardZone, new PositionComponent(8)]);
        var otherCard = new Card(new(23), [new ZoneComponent(otherDiscard.Id), new PositionComponent(0)]);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([player]);
        entities.Setup(x => x.Query<Zone>())
            .Returns([otherDiscard, table, discard, hand]);
        entities.Setup(x => x.Query<Card>())
            .Returns([newer, oldest, middle, otherCard]);

        var state = Mock.Of<IReadOnlyGameState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(play, state, writer.Object);

        // Assert
        events.Should().HaveCount(2);

        var refill = events[0].Should().BeOfType<HandRefilledEvent>().Which;
        refill.GameId.Should().Be(play.GameId);
        refill.HandId.Should().Be(hand.Id);
        refill.CardIds.Should().Equal(oldest.Id, middle.Id, newer.Id);

        events[1].Should().Be(new CardPlayedEvent(play.GameId, player.Id, oldest.Id, table.Id));
    }

    [Theory(DisplayName = "Refills only empty hands at turn end.")]
    [InlineData(12, 12, new[] { 10 })]
    [InlineData(13, 13, new[] { 11 })]
    [InlineData(12, 10, new int[] { })]
    [InlineData(13, 11, new int[] { })]
    [Trait("Category", "Unit")]
    public void CanRefillHandsAtTurnEnd(int newerCardZone, int olderCardZone, int[] refilledHandIds)
    {
        // Arrange
        var previousPlayer = new EntityId(1);
        var nextPlayer = new EntityId(2);
        var ended = new TurnEndedEvent(new(Guid.NewGuid()), previousPlayer);

        var previousOwner = new OwnerComponent(previousPlayer);
        var nextOwner = new OwnerComponent(nextPlayer);
        var hand = new ZoneRoleComponent(ZoneRole.Hand);
        var slot = new ZoneRoleComponent(ZoneRole.Slot);
        var discard = new TemplateComponent(SlotTemplates.Discard);
        Zone[] zones = [
            new(new(13), [slot, discard, nextOwner]),
            new(new(12), [slot, discard, previousOwner]),
            new(new(10), [hand, previousOwner]),
            new(new(11), [hand, nextOwner])
        ];

        var newer = new Card(new(20), [new ZoneComponent(new(newerCardZone)), new PositionComponent(12)]);
        var older = new Card(new(21), [new ZoneComponent(new(olderCardZone)), new PositionComponent(4)]);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Zone>())
            .Returns(zones);
        entities.Setup(x => x.Query<Card>())
            .Returns([newer, older]);

        var turns = Mock.Of<IReadOnlyTurnAutomat>(x => x.ActivePlayer == nextPlayer, MockBehavior.Strict);
        var state = Mock.Of<IReadOnlyGameState>(
            x => x.Entities == entities.Object && x.TurnAutomat == turns,
            MockBehavior.Strict);

        var refills = new List<HandRefilledEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<HandRefilledEvent>()))
            .Callback<IGameEvent>(e => refills.Add((HandRefilledEvent)e));

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(ended, state, writer.Object);

        // Assert
        var expected = refilledHandIds.Select(id => new HandRefilledEvent(ended.GameId, new(id), [older.Id, newer.Id]));
        refills.Should().BeEquivalentTo(expected, options => options.WithStrictOrdering());
    }

    [Fact(DisplayName = "Rejects a play when hand and discard are empty.")]
    [Trait("Category", "Unit")]
    public void CanNotPlayWithoutCards()
    {
        // Arrange
        var play = new PlayCardEvent(new(Guid.NewGuid()), new(Guid.NewGuid()));
        var player = new Player(new(1), [new PlayerIdentifierComponent(play.PlayerId)]);

        var owner = new OwnerComponent(player.Id);
        var slot = new ZoneRoleComponent(ZoneRole.Slot);
        var hand = new Zone(new(10), [new ZoneRoleComponent(ZoneRole.Hand), owner]);
        var table = new Zone(new(11), [slot, new TemplateComponent(SlotTemplates.Table), owner]);
        var discard = new Zone(new(12), [slot, new TemplateComponent(SlotTemplates.Discard), owner]);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([player]);
        entities.Setup(x => x.Query<Zone>())
            .Returns([hand, table, discard]);
        entities.Setup(x => x.Query<Card>())
            .Returns([]);

        var state = Mock.Of<IReadOnlyGameState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var writes = 0;
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback(() => writes++);

        var system = new PlayCardSystem();

        // Act
        var exception = Record.Exception(() => system.OnEvent(play, state, writer.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();

        writes.Should().Be(0);
    }

    [Theory(DisplayName = "Moves a played card to the recorded table and position.")]
    [InlineData(0)]
    [InlineData(2)]
    [Trait("Category", "Unit")]
    public void CanApplyPlayedCard(int position)
    {
        // Arrange
        var player = new EntityId(1);
        var table = TestEntityFactory.CreateZone(new(11), [new OwnerComponent(player)]);
        var card = TestEntityFactory.CreateCard(
            new(20), 
            [
                new ZoneComponent(new(10)),
                new OwnerComponent(new(2)),
                new PositionComponent(4)
            ]);
        var played = new CardPlayedEvent(new(Guid.NewGuid()), player, card.Id, table.Id, position);

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Get<Zone>(table.Id))
            .Returns(table);
        entities.Setup(x => x.Get<Card>(card.Id))
            .Returns(card);

        var state = Mock.Of<IGameState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(played, state);

        // Assert
        card.Get<ZoneComponent>().CurrentZoneId.Should().Be(table.Id);
        card.Get<OwnerComponent>().CurrentOwnerId.Should().Be(player);
        card.Get<PositionComponent>().Position.Should().Be(position);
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
        var refill = new HandRefilledEvent(new(Guid.NewGuid()), hand.Id, [oldest.Id, middle.Id, newer.Id]);

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Get<Zone>(hand.Id))
            .Returns(hand);
        entities.Setup(x => x.Get<Card>(newer.Id))
            .Returns(newer);
        entities.Setup(x => x.Get<Card>(oldest.Id))
            .Returns(oldest);
        entities.Setup(x => x.Get<Card>(middle.Id))
            .Returns(middle);

        var state = Mock.Of<IGameState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(refill, state);

        // Assert
        Card[] cardsInOrder = [oldest, middle, newer];
        cardsInOrder.Should().OnlyContain(card => card.Get<ZoneComponent>().CurrentZoneId == hand.Id);
        cardsInOrder.Should().OnlyContain(card => card.Get<OwnerComponent>().CurrentOwnerId == player);
        cardsInOrder.Select(card => card.Get<PositionComponent>().Position).Should().Equal(0, 1, 2);
    }
}
