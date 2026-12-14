using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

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

        var state = Mock.Of<IReadOnlyMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IMatchEvent>();
        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IMatchEvent>()))
            .Callback<IMatchEvent>(events.Add);

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(play, state, writer.Object);

        // Assert
        events.Should().Equal(new CardPlayedEvent(play.MatchId, new(playerId), new(topCardId), new(tableId), position));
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

        var state = Mock.Of<IReadOnlyMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IMatchEvent>();
        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IMatchEvent>()))
            .Callback<IMatchEvent>(events.Add);

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(play, state, writer.Object);

        // Assert
        events.Should().Equal(new CardPlayedEvent(play.MatchId, player.Id, card.Id, table.Id));
    }

    [Fact(DisplayName = "A play event with an empty hand fails even if the discard contains a card.")]
    [Trait("Category", "Unit")]
    public void CannotPlayFromDiscardWhenHandIsEmpty()
    {
        // Arrange
        var play = new PlayCardEvent(new(Guid.NewGuid()), new(Guid.NewGuid()));
        var player = new Player(new(1), [new PlayerIdentifierComponent(play.PlayerId)]);

        var owner = new OwnerComponent(player.Id);
        var slot = new ZoneRoleComponent(ZoneRole.Slot);
        var hand = new Zone(new(10), [new ZoneRoleComponent(ZoneRole.Hand), owner]);
        var table = new Zone(new(11), [slot, new TemplateComponent(SlotTemplates.Table), owner]);
        var discard = new Zone(new(12), [slot, new TemplateComponent(SlotTemplates.Discard), owner]);

        var discarded = new Card(new(20), [owner, new ZoneComponent(discard.Id), new PositionComponent(0)]);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([player]);
        entities.Setup(x => x.Query<Zone>())
            .Returns([hand, table, discard]);
        entities.Setup(x => x.Query<Card>())
            .Returns([discarded]);

        var state = Mock.Of<IReadOnlyMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var writes = 0;
        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IMatchEvent>()))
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

        var state = Mock.Of<IMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var system = new PlayCardSystem();

        // Act
        system.OnEvent(played, state);

        // Assert
        card.Get<ZoneComponent>().CurrentZoneId.Should().Be(table.Id);
        card.Get<OwnerComponent>().CurrentOwnerId.Should().Be(player);
        card.Get<PositionComponent>().Position.Should().Be(position);
    }
}
