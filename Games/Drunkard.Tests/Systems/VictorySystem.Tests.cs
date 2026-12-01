using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Systems;

public sealed class VictorySystemTests
{
    [Fact(DisplayName = "Can announce the winner when the loser has no cards after the award.")]
    [Trait("Category", "Unit")]
    public void CanAnnounceWinnerAfterBattle()
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var winner = new EntityId(81);
        var loser = new EntityId(73);

        var winnerDiscard = new EntityId(337);
        var opening = new EntityId(135);
        var closing = new EntityId(113);

        var state = new TestGameStateBuilder()
            .WithSlot(winnerDiscard, winner, SlotTemplates.Discard)
            .WithHand(new(45), loser)
            .WithSlot(new(101), loser, SlotTemplates.Discard)
            .WithCard(opening, winnerDiscard, position: 0)
            .WithCard(closing, winnerDiscard, position: 1)
            .Build();

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new VictorySystem();
        var battle = new BattleResolvedEvent(
            gameId,
            opening,
            closing,
            winner,
            loser,
            winnerDiscard,
            FirstPosition: 0);

        // Act
        system.OnEvent(battle, state, writer.Object);

        // Assert
        events.Should().ContainSingle().Which.Should().Be(new GameWonEvent(gameId, winner));
    }

    [Theory(DisplayName = "Can end the active player's turn when the loser has a card in hand or discard.")]
    [InlineData(45)]
    [InlineData(101)]
    [Trait("Category", "Unit")]
    public void CanEndTurnWhenLoserHasCards(int remainingCardZone)
    {
        // Arrange
        var winner = new EntityId(81);
        var loser = new EntityId(73);

        var state = new TestGameStateBuilder()
            .WithHand(new(45), loser)
            .WithSlot(new(101), loser, SlotTemplates.Discard)
            .WithCard(new(155), new(remainingCardZone), position: 0)
            .Build();
        state.TurnAutomat.SetCycle([winner, loser]);

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new VictorySystem();
        var battle = new BattleResolvedEvent(
            new(Guid.NewGuid()),
            new(135),
            new(113),
            winner,
            loser,
            new(337),
            FirstPosition: 0);

        // Act
        system.OnEvent(battle, state, writer.Object);

        // Assert
        events.Should().ContainSingle()
            .Which.Should().Be(new TurnEndedEvent(battle.GameId, winner));
    }

    [Fact(DisplayName = "Can apply a recorded victory to finish the game.")]
    [Trait("Category", "Unit")]
    public void CanFinishGame()
    {
        // Arrange
        var statuses = new List<GameStatus>();
        var state = new Mock<IGameState>(MockBehavior.Strict);
        state.Setup(x => x.ChangeStatus(GameStatus.Finished))
            .Callback<GameStatus>(statuses.Add);

        var @event = new GameWonEvent(new(Guid.NewGuid()), new(81));
        var system = new VictorySystem();

        // Act
        system.OnEvent(@event, state.Object);

        // Assert
        statuses.Should().Equal(GameStatus.Finished);
    }
}
