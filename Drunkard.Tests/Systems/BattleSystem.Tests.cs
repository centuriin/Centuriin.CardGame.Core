using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Domain;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Systems;

public sealed class BattleSystemTests
{
    private readonly EntityId _first = new(81);
    private readonly EntityId _second = new(73);
    private readonly EntityId _firstTable = new(61);
    private readonly EntityId _secondTable = new(12);
    private readonly EntityId _firstDiscard = new(337);
    private readonly EntityId _secondDiscard = new(101);

    [Fact(DisplayName = "Can end the turn when a player's last card opens a battle.")]
    [Trait("Category", "Unit")]
    public void CanEndTurnWhenLastCardOpensBattle()
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var state = new TestGameStateBuilder()
            .WithPlayer(_first, PlayerRole.Participant)
            .WithPlayer(_second, PlayerRole.Participant)
            .WithSlot(_firstTable, _first, SlotTemplates.Table)
            .WithSlot(_secondTable, _second, SlotTemplates.Table)
            .WithCard(new(new(135), [new ZoneComponent(_firstTable), new RankComponent(CardRank.Ace)]))
            .Build();

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new BattleSystem(Mock.Of<Random>(MockBehavior.Strict));

        var played = new CardPlayedEvent(gameId, _first, new(135), _firstTable);

        // Act
        system.OnEvent(played, state, writer.Object);

        // Assert
        events.Should().ContainSingle()
            .Which.Should().Be(new TurnEndedEvent(gameId, _first));
    }

    [Theory(DisplayName = "Can award the battle by rank and append both cards to the winning participant's discard.")]
    [InlineData(CardRank.Ace, CardRank.Two, 81, 73, 337)]
    [InlineData(CardRank.Five, CardRank.Jack, 73, 81, 101)]
    [Trait("Category", "Unit")]
    public void CanAwardBattleByRank(
        CardRank openingRank,
        CardRank closingRank,
        int winner,
        int loser,
        int destination)
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var opening = new Card(new(135), [
            new ZoneComponent(_firstTable), new RankComponent(openingRank), new SuitComponent(CardSuit.Clubs)]);
        var closing = new Card(new(113), [
            new ZoneComponent(_secondTable), new RankComponent(closingRank), new SuitComponent(CardSuit.Spades)]);

        var otherSlot = new EntityId(40);
        var otherCard = new Card(new(193), [new ZoneComponent(otherSlot), new RankComponent(CardRank.Ace)]);

        var state = CreateBattleLayout()
            .WithSlot(otherSlot, _first, new(60))
            .WithCard(closing)
            .WithCard(otherCard)
            .WithCard(opening)
            .WithCard(new(143), _firstDiscard, position: 9)
            .WithCard(new(104), _secondDiscard, position: 9)
            .Build();

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new BattleSystem(Mock.Of<Random>(MockBehavior.Strict));
        var played = new CardPlayedEvent(gameId, _second, closing.Id, _secondTable);

        // Act
        system.OnEvent(played, state, writer.Object);

        // Assert
        events.Should().ContainSingle()
            .Which.Should().Be(new BattleResolvedEvent(
                gameId,
                opening.Id,
                closing.Id,
                new(winner),
                new(loser),
                new(destination),
                FirstPosition: 10));
    }

    [Theory(DisplayName = "Can choose either participant with one draw when their ranks tie.")]
    [InlineData(0, 81, 73, 337)]
    [InlineData(1, 73, 81, 101)]
    [Trait("Category", "Unit")]
    public void CanAwardTieWithOneDraw(int draw, int winner, int loser, int destination)
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var rank = new RankComponent(CardRank.Queen);
        var opening = new Card(new(122), [new ZoneComponent(_firstTable), rank, new SuitComponent(CardSuit.Spades)]);
        var closing = new Card(new(103), [new ZoneComponent(_secondTable), rank, new SuitComponent(CardSuit.Hearts)]);

        var state = CreateBattleLayout()
            .WithCard(opening)
            .WithCard(closing)
            .Build();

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
        var played = new CardPlayedEvent(gameId, _second, closing.Id, _secondTable);

        // Act
        system.OnEvent(played, state, writer.Object);

        // Assert
        draws.Should().Be(1);
        events.Should().ContainSingle()
            .Which.Should().Be(new BattleResolvedEvent(
                gameId,
                opening.Id,
                closing.Id,
                new(winner),
                new(loser),
                new(destination),
                FirstPosition: 0));
    }

    [Fact(DisplayName = "Can move both awarded cards in play order and leave unrelated cards in place.")]
    [Trait("Category", "Unit")]
    public void CanApplyBattleResult()
    {
        // Arrange
        var discard = new Zone(_secondDiscard, [new OwnerComponent(_second)]);
        var older = new Card(new(193), [new ZoneComponent(discard.Id), new PositionComponent(3)]);
        var newer = new Card(new(143), [new ZoneComponent(discard.Id), new PositionComponent(9)]);
        var opening = new Card(new(135), [new ZoneComponent(_firstTable), new OwnerComponent(_first)]);
        var closing = new Card(new(113), [new ZoneComponent(_secondTable), new OwnerComponent(_second)]);

        var otherSlot = new EntityId(40);
        var otherCard = new Card(new(103), [new ZoneComponent(otherSlot), new OwnerComponent(_first)]);

        var state = new TestGameStateBuilder()
            .WithZone(discard)
            .WithCard(newer)
            .WithCard(closing)
            .WithCard(otherCard)
            .WithCard(opening)
            .WithCard(older)
            .Build();

        var @event = new BattleResolvedEvent(
            new(Guid.NewGuid()),
            opening.Id,
            closing.Id,
            _second,
            _first,
            discard.Id,
            FirstPosition: 10);

        var system = new BattleSystem(Mock.Of<Random>(MockBehavior.Strict));

        // Act
        system.OnEvent(@event, state);

        // Assert
        var cards = state.Entities.Query<Card>().ToList();
        var wonCards = cards
            .Where(card => card.Get<ZoneComponent>().CurrentZoneId == discard.Id)
            .OrderBy(card => card.Get<PositionComponent>().Position)
            .Select(card => (card.Id, card.Get<PositionComponent>().Position));

        wonCards.Should().Equal((older.Id, 3), (newer.Id, 9), (opening.Id, 10), (closing.Id, 11));

        opening.Get<OwnerComponent>().CurrentOwnerId.Should().Be(_second);
        closing.Get<OwnerComponent>().CurrentOwnerId.Should().Be(_second);
        cards.Should().NotContain(card => card.Get<ZoneComponent>().CurrentZoneId == _firstTable);
        cards.Should().NotContain(card => card.Get<ZoneComponent>().CurrentZoneId == _secondTable);

        otherCard.Get<ZoneComponent>().CurrentZoneId.Should().Be(otherSlot);
        otherCard.Get<OwnerComponent>().CurrentOwnerId.Should().Be(_first);
    }

    private TestGameStateBuilder CreateBattleLayout()
    {
        return new TestGameStateBuilder()
            .WithPlayer(_second, PlayerRole.Participant)
            .WithPlayer(_first, PlayerRole.Participant)
            .WithSlot(_secondTable, _second, SlotTemplates.Table)
            .WithSlot(_firstDiscard, _first, SlotTemplates.Discard)
            .WithSlot(_firstTable, _first, SlotTemplates.Table)
            .WithSlot(_secondDiscard, _second, SlotTemplates.Discard);
    }
}
