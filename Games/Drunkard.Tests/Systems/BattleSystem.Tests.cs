using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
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

public sealed class BattleSystemTests
{
    [Fact(DisplayName = "Ends the turn when the last card opens a battle.")]
    [Trait("Category", "Unit")]
    public void CanEndTurnWhenLastCardOpensBattle()
    {
        // Arrange
        var participant = new PlayerRoleComponent(PlayerRole.Participant);
        var first = new Player(new(1), [participant]);
        var second = new Player(new(2), [participant]);

        var slot = new ZoneRoleComponent(ZoneRole.Slot);
        var table = new TemplateComponent(SlotTemplates.Table);
        var firstTable = new Zone(new(10), [slot, table, new OwnerComponent(first.Id)]);
        var secondTable = new Zone(new(11), [slot, table, new OwnerComponent(second.Id)]);

        var card = new Card(new(20), [new ZoneComponent(firstTable.Id), new RankComponent(CardRank.Ace)]);
        var played = new CardPlayedEvent(new(Guid.NewGuid()), first.Id, card.Id, firstTable.Id);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([first, second]);
        entities.Setup(x => x.Query<Zone>())
            .Returns([firstTable, secondTable]);
        entities.Setup(x => x.Query<Card>())
            .Returns([card]);

        var state = Mock.Of<IReadOnlyGameState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new BattleSystem(Mock.Of<Random>(MockBehavior.Strict));

        // Act
        system.OnEvent(played, state, writer.Object);

        // Assert
        events.Should().Equal(new TurnEndedEvent(played.GameId, first.Id));
    }

    [Theory(DisplayName = "Awards both cards to the higher rank.")]
    [InlineData(CardRank.Ace, CardRank.Two, true)]
    [InlineData(CardRank.Five, CardRank.Jack, false)]
    [Trait("Category", "Unit")]
    public void CanAwardBattleByRank(CardRank openingRank, CardRank closingRank, bool openingWins)
    {
        // Arrange
        var participant = new PlayerRoleComponent(PlayerRole.Participant);
        var first = new Player(new(1), [participant]);
        var second = new Player(new(2), [participant]);

        var firstOwner = new OwnerComponent(first.Id);
        var secondOwner = new OwnerComponent(second.Id);
        var slot = new ZoneRoleComponent(ZoneRole.Slot);
        var table = new TemplateComponent(SlotTemplates.Table);
        var discard = new TemplateComponent(SlotTemplates.Discard);

        var firstTable = new Zone(new(10), [slot, table, firstOwner]);
        var secondTable = new Zone(new(11), [slot, table, secondOwner]);
        var firstDiscard = new Zone(new(12), [slot, discard, firstOwner]);
        var secondDiscard = new Zone(new(13), [slot, discard, secondOwner]);
        var otherSlot = new Zone(new(14), [slot, new TemplateComponent(new(60)), firstOwner]);

        var opening = new Card(new(20), [
            new ZoneComponent(firstTable.Id), new RankComponent(openingRank), new SuitComponent(CardSuit.Clubs)
        ]);
        var closing = new Card(new(21), [
            new ZoneComponent(secondTable.Id), new RankComponent(closingRank), new SuitComponent(CardSuit.Spades)
        ]);
        var otherCard = new Card(new(22), [new ZoneComponent(otherSlot.Id), new RankComponent(CardRank.Ace)]);

        var firstDiscardedCard = new Card(new(23), [new ZoneComponent(firstDiscard.Id), new PositionComponent(9)]);
        var secondDiscardedCard = new Card(new(24), [new ZoneComponent(secondDiscard.Id), new PositionComponent(9)]);

        var played = new CardPlayedEvent(new(Guid.NewGuid()), second.Id, closing.Id, secondTable.Id);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([second, first]);
        entities.Setup(x => x.Query<Zone>())
            .Returns([secondTable, firstDiscard, firstTable, secondDiscard, otherSlot]);
        entities.Setup(x => x.Query<Card>())
            .Returns([closing, otherCard, opening, firstDiscardedCard, secondDiscardedCard]);
        entities.Setup(x => x.Get<Card>(closing.Id))
            .Returns(closing);

        var state = Mock.Of<IReadOnlyGameState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new BattleSystem(Mock.Of<Random>(MockBehavior.Strict));

        // Act
        system.OnEvent(played, state, writer.Object);

        // Assert
        var (winner, loser, discardId) = openingWins
            ? (first.Id, second.Id, firstDiscard.Id)
            : (second.Id, first.Id, secondDiscard.Id);
        events.Should().Equal(
            new BattleResolvedEvent(played.GameId, opening.Id, closing.Id, winner, loser, discardId, FirstPosition: 10));
    }

    [Theory(DisplayName = "Breaks a rank tie with one random draw.")]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [Trait("Category", "Unit")]
    public void CanAwardTieWithOneDraw(int draw, bool openingWins)
    {
        // Arrange
        var participant = new PlayerRoleComponent(PlayerRole.Participant);
        var first = new Player(new(1), [participant]);
        var second = new Player(new(2), [participant]);

        var firstOwner = new OwnerComponent(first.Id);
        var secondOwner = new OwnerComponent(second.Id);
        var slot = new ZoneRoleComponent(ZoneRole.Slot);
        var table = new TemplateComponent(SlotTemplates.Table);
        var discard = new TemplateComponent(SlotTemplates.Discard);

        var firstTable = new Zone(new(10), [slot, table, firstOwner]);
        var secondTable = new Zone(new(11), [slot, table, secondOwner]);
        var firstDiscard = new Zone(new(12), [slot, discard, firstOwner]);
        var secondDiscard = new Zone(new(13), [slot, discard, secondOwner]);

        var rank = new RankComponent(CardRank.Queen);
        var opening = new Card(new(20), [new ZoneComponent(firstTable.Id), rank, new SuitComponent(CardSuit.Spades)]);
        var closing = new Card(new(21), [new ZoneComponent(secondTable.Id), rank, new SuitComponent(CardSuit.Hearts)]);
        var played = new CardPlayedEvent(new(Guid.NewGuid()), second.Id, closing.Id, secondTable.Id);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([second, first]);
        entities.Setup(x => x.Query<Zone>())
            .Returns([secondTable, firstDiscard, firstTable, secondDiscard]);
        entities.Setup(x => x.Query<Card>())
            .Returns([opening, closing]);
        entities.Setup(x => x.Get<Card>(closing.Id))
            .Returns(closing);

        var state = Mock.Of<IReadOnlyGameState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var draws = 0;
        var random = new Mock<Random>(MockBehavior.Strict);
        random.Setup(x => x.Next(2))
            .Callback(() => draws++)
            .Returns(draw);

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new BattleSystem(random.Object);

        // Act
        system.OnEvent(played, state, writer.Object);

        // Assert
        var (winner, loser, discardId) = openingWins
            ? (first.Id, second.Id, firstDiscard.Id)
            : (second.Id, first.Id, secondDiscard.Id);
        events.Should().Equal(
            new BattleResolvedEvent(played.GameId, opening.Id, closing.Id, winner, loser, discardId, FirstPosition: 0));

        draws.Should().Be(1);
    }

    [Fact(DisplayName = "Moves awarded cards to the discard in play order.")]
    [Trait("Category", "Unit")]
    public void CanApplyBattleResult()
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

        var opening = TestEntityFactory.CreateCard(new(22), [new ZoneComponent(firstTable), firstOwner]);
        var closing = TestEntityFactory.CreateCard(new(23), [new ZoneComponent(secondTable), secondOwner]);
        var battle = new BattleResolvedEvent(
            new(Guid.NewGuid()), opening.Id, closing.Id, second, first, discard.Id, FirstPosition: 10);

        var otherSlot = new EntityId(14);
        var otherCard = TestEntityFactory.CreateCard(new(24), [new ZoneComponent(otherSlot), firstOwner]);

        EditableEntity<Card>[] cards = [newer, closing, otherCard, opening, older];

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Get<Zone>(discard.Id))
            .Returns(discard);
        entities.Setup(x => x.Get<Card>(It.IsAny<EntityId>()))
            .Returns((EntityId id) => cards.Single(card => card.Id == id));
        entities.Setup(x => x.Query<Card>())
            .Returns(cards);

        var state = Mock.Of<IGameState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var system = new BattleSystem(Mock.Of<Random>(MockBehavior.Strict));

        // Act
        system.OnEvent(battle, state);

        // Assert
        var wonCards = cards
            .Where(card => card.Get<ZoneComponent>().CurrentZoneId == discard.Id)
            .OrderBy(card => card.Get<PositionComponent>().Position)
            .Select(card => (card.Id, card.Get<PositionComponent>().Position));

        wonCards.Should().Equal((older.Id, 3), (newer.Id, 9), (opening.Id, 10), (closing.Id, 11));
        opening.Get<OwnerComponent>().CurrentOwnerId.Should().Be(second);
        closing.Get<OwnerComponent>().CurrentOwnerId.Should().Be(second);

        cards.Should().NotContain(card => card.Get<ZoneComponent>().CurrentZoneId == firstTable);
        cards.Should().NotContain(card => card.Get<ZoneComponent>().CurrentZoneId == secondTable);

        otherCard.Get<ZoneComponent>().CurrentZoneId.Should().Be(otherSlot);
        otherCard.Get<OwnerComponent>().CurrentOwnerId.Should().Be(first);
    }
}
