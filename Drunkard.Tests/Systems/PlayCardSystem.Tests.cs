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
    [Theory(DisplayName = "Can choose the top card and table slot of either participant.")]
    [InlineData(81, 201, 61)]
    [InlineData(73, 303, 12)]
    [Trait("Category", "Unit")]
    public void CanPlayTopCard(int playerEntityId, int cardId, int tableId)
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var first = new EntityId(81);
        var second = new EntityId(73);
        var firstActor = new PlayerId(Guid.NewGuid());
        var secondActor = new PlayerId(Guid.NewGuid());
        var player = new EntityId(playerEntityId);
        var actor = player == first ? firstActor : secondActor;
        var firstHand = new EntityId(29);
        var secondHand = new EntityId(45);

        var state = new TestGameStateBuilder()
            .WithPlayer(first, PlayerRole.Participant)
            .WithPlayer(second, PlayerRole.Participant)
            .WithSlot(new(12), second, SlotTemplates.Table)
            .WithHand(firstHand, first)
            .WithSlot(new(61), first, SlotTemplates.Table)
            .WithHand(secondHand, second)
            .WithCard(new(100), firstHand, position: 7)
            .WithCard(new(201), firstHand, position: 3)
            .WithCard(new(103), secondHand, position: 6)
            .WithCard(new(303), secondHand, position: 0)
            .Build();
        _ = state.Entities.Get<Player>(first).Set(new PlayerIdentifierComponent(firstActor));
        _ = state.Entities.Get<Player>(second).Set(new PlayerIdentifierComponent(secondActor));

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(new PlayCardEvent(gameId, actor), state, writer.Object);

        // Assert
        events.Should().ContainSingle()
            .Which.Should().Be(new CardPlayedEvent(gameId, player, new(cardId), new(tableId)));
    }

    [Fact(DisplayName = "Can request that a participant's last card be moved to the table.")]
    [Trait("Category", "Unit")]
    public void CanPlayLastCard()
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var actor = new PlayerId(Guid.NewGuid());
        var player = new Player(new(81), [new PlayerIdentifierComponent(actor)]);
        var owner = new OwnerComponent(player.Id);

        var hand = new Zone(new(29), [new ZoneRoleComponent(ZoneRole.Hand), owner]);
        var table = new Zone(new(61), [
            new ZoneRoleComponent(ZoneRole.Slot), new TemplateComponent(SlotTemplates.Table), owner]);
        var card = new Card(new(102), [new ZoneComponent(hand.Id), new PositionComponent(2)]);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>()).Returns([player]);
        entities.Setup(x => x.Query<Zone>()).Returns([table, hand]);
        entities.Setup(x => x.Query<Card>()).Returns([card]);

        var state = Mock.Of<IReadOnlyGameState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(new PlayCardEvent(gameId, actor), state, writer.Object);

        // Assert
        events.Should().ContainSingle()
            .Which.Should().Be(new CardPlayedEvent(gameId, player.Id, card.Id, table.Id));
    }

    [Fact(DisplayName = "Can record the discard order and publish the refill before playing the oldest card.")]
    [Trait("Category", "Unit")]
    public void CanQueueRefillBeforePlayingFirstDiscard()
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var playerId = new EntityId(73);
        var actor = new PlayerId(Guid.NewGuid());
        var hand = new EntityId(45);
        var table = new EntityId(12);
        var discard = new EntityId(59);
        var otherDiscard = new EntityId(37);

        var newer = new EntityId(117);
        var oldest = new EntityId(233);
        var middle = new EntityId(190);

        var state = new TestGameStateBuilder()
            .WithPlayer(playerId, PlayerRole.Participant)
            .WithSlot(otherDiscard, new(81), SlotTemplates.Discard)
            .WithSlot(table, playerId, SlotTemplates.Table)
            .WithSlot(discard, playerId, SlotTemplates.Discard)
            .WithHand(hand, playerId)
            .WithCard(newer, discard, position: 12)
            .WithCard(oldest, discard, position: 4)
            .WithCard(middle, discard, position: 8)
            .WithCard(new(125), otherDiscard, position: 0)
            .Build();
        _ = state.Entities.Get<Player>(playerId).Set(new PlayerIdentifierComponent(actor));

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(new PlayCardEvent(gameId, actor), state, writer.Object);

        // Assert
        events.Select(@event => @event.GetType()).Should().Equal(typeof(HandRefilledEvent), typeof(CardPlayedEvent));

        var refill = events.OfType<HandRefilledEvent>().Single();
        refill.GameId.Should().Be(gameId);
        refill.HandId.Should().Be(hand);
        refill.CardIds.Should().Equal(oldest, middle, newer);

        events.OfType<CardPlayedEvent>().Should().ContainSingle()
            .Which.Should().Be(new CardPlayedEvent(gameId, playerId, oldest, table));
    }

    [Theory(DisplayName = "Refills empty hands from each participant's discard in position order at turn end.")]
    [InlineData(59, 59, 45, 1, new int[] { 233, 117 })]
    [InlineData(45, 59, 45, 0, new int[] { })]
    [InlineData(37, 37, 29, 1, new int[] { 233, 117 })]
    [InlineData(29, 29, 29, 0, new int[] { })]
    [Trait("Category", "Unit")]
    public void CanRefillHandsAtTurnEnd(
        int firstCardZoneId,
        int secondCardZoneId,
        int expectedHandId,
        int expectedEventCount,
        int[] expectedCardIds)
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var playerId = new EntityId(73);
        var nextPlayer = new EntityId(81);
        var expectedRefill = new HandRefilledEvent(
            gameId,
            new EntityId(expectedHandId),
            expectedCardIds.Select(id => new EntityId(id)).ToArray());

        var state = new TestGameStateBuilder()
            .WithPlayer(playerId, PlayerRole.Participant)
            .WithPlayer(nextPlayer, PlayerRole.Participant)
            .WithSlot(new(37), nextPlayer, SlotTemplates.Discard)
            .WithSlot(new(59), playerId, SlotTemplates.Discard)
            .WithHand(new(45), playerId)
            .WithHand(new(29), nextPlayer)
            .WithCard(new(117), new(firstCardZoneId), position: 12)
            .WithCard(new(233), new(secondCardZoneId), position: 4)
            .Build();

        state.TurnAutomat.SetCycle([nextPlayer, playerId]);

        var events = new List<HandRefilledEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<HandRefilledEvent>()))
            .Callback<IGameEvent>(@event => events.Add((HandRefilledEvent)@event));

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(new TurnEndedEvent(gameId, playerId), state, writer.Object);

        // Assert
        events.Should().BeEquivalentTo(
            Enumerable.Repeat(expectedRefill, expectedEventCount),
            options => options.WithStrictOrdering());
    }

    [Fact(DisplayName = "Cannot play from an empty hand and discard before publishing any event.")]
    [Trait("Category", "Unit")]
    public void CanNotPlayWithoutCards()
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var actor = new PlayerId(Guid.NewGuid());
        var player = new Player(new(81), [new PlayerIdentifierComponent(actor)]);
        var owner = new OwnerComponent(player.Id);

        Zone[] zones = [
            new(new(49), [new ZoneRoleComponent(ZoneRole.Hand), owner]),
            new(new(61), [new ZoneRoleComponent(ZoneRole.Slot), new TemplateComponent(SlotTemplates.Table), owner]),
            new(new(12), [new ZoneRoleComponent(ZoneRole.Slot), new TemplateComponent(SlotTemplates.Discard), owner])
        ];

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>()).Returns([player]);
        entities.Setup(x => x.Query<Zone>()).Returns(zones);
        entities.Setup(x => x.Query<Card>()).Returns([]);

        var state = Mock.Of<IReadOnlyGameState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new PlayCardSystem();

        // Act
        var exception = Record.Exception(() =>
            system.OnEvent(new PlayCardEvent(gameId, actor), state, writer.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        events.Should().BeEmpty();
    }

    [Fact(DisplayName = "Can apply a played card to the recorded table slot.")]
    [Trait("Category", "Unit")]
    public void CanApplyPlayedCard()
    {
        // Arrange
        var player = new EntityId(81);
        var table = new Zone(new(61), [new OwnerComponent(player)]);
        var card = new Card(new(101),
            [new ZoneComponent(new(29)), new OwnerComponent(player), new PositionComponent(4)]);

        var state = new TestGameStateBuilder()
            .WithZone(table)
            .WithCard(card)
            .Build();

        var @event = new CardPlayedEvent(new(Guid.NewGuid()), player, card.Id, table.Id);
        var system = new PlayCardSystem();

        // Act
        system.OnEvent(@event, state);

        // Assert
        card.Get<ZoneComponent>().CurrentZoneId.Should().Be(table.Id);
        card.Get<OwnerComponent>().CurrentOwnerId.Should().Be(player);
        card.Get<PositionComponent>().Position.Should().Be(0);
    }

    [Fact(DisplayName = "Can apply the recorded refill order to the hand positions.")]
    [Trait("Category", "Unit")]
    public void CanApplyRefillInRecordedOrder()
    {
        // Arrange
        var player = new EntityId(81);
        var hand = new Zone(new(29), [new OwnerComponent(player)]);
        var discard = new ZoneComponent(new(37));
        var newer = new Card(new(101), [discard, new PositionComponent(12)]);
        var oldest = new Card(new(250), [discard, new PositionComponent(5)]);
        var middle = new Card(new(170), [discard, new PositionComponent(8)]);

        var state = new TestGameStateBuilder()
            .WithZone(hand)
            .WithCard(newer)
            .WithCard(oldest)
            .WithCard(middle)
            .Build();

        var @event = new HandRefilledEvent(new(Guid.NewGuid()), hand.Id, [oldest.Id, middle.Id, newer.Id]);
        var system = new PlayCardSystem();

        // Act
        system.OnEvent(@event, state);

        // Assert
        Card[] cardsInOrder = [oldest, middle, newer];
        cardsInOrder.Should().OnlyContain(card => card.Get<ZoneComponent>().CurrentZoneId == hand.Id);
        cardsInOrder.Should().OnlyContain(card => card.Get<OwnerComponent>().CurrentOwnerId == player);
        cardsInOrder.Select(card => card.Get<PositionComponent>().Position).Should().Equal(0, 1, 2);
    }
}
