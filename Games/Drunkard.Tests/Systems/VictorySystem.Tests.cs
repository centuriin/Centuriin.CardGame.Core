using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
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

public sealed class VictorySystemTests
{
    [Fact(DisplayName = "Announces victory when the loser has no cards.")]
    [Trait("Category", "Unit")]
    public void CanAnnounceWinnerAfterBattle()
    {
        // Arrange
        var winner = new EntityId(1);
        var loser = new EntityId(2);
        var winnerDiscard = new EntityId(10);
        var battle = new BattleResolvedEvent(new(Guid.NewGuid()), new(20), new(21), winner, loser, winnerDiscard, 0);

        var loserOwner = new OwnerComponent(loser);
        Zone[] zones = [
            new(new(11), [loserOwner, new ZoneRoleComponent(ZoneRole.Hand)]),
            new(new(12), [loserOwner, new ZoneRoleComponent(ZoneRole.Slot), new TemplateComponent(SlotTemplates.Discard)])
        ];

        var discard = new ZoneComponent(winnerDiscard);
        Card[] cards = [new(battle.OpeningCardId, [discard]), new(battle.ClosingCardId, [discard])];

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Zone>())
            .Returns(zones);
        entities.Setup(x => x.Query<Card>())
            .Returns(cards);

        var state = Mock.Of<IReadOnlyMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IMatchEvent>();
        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IMatchEvent>()))
            .Callback<IMatchEvent>(events.Add);

        var system = new VictorySystem();

        // Act
        system.OnEvent(battle, state, writer.Object);

        // Assert
        events.Should().Equal(new MatchWonEvent(battle.MatchId, winner));
    }

    [Theory(DisplayName = "Ends the active turn when the loser still has cards.")]
    [InlineData(11)]
    [InlineData(12)]
    [Trait("Category", "Unit")]
    public void CanEndTurnWhenLoserHasCards(int remainingCardZone)
    {
        // Arrange
        var winner = new EntityId(1);
        var loser = new EntityId(2);
        var battle = new BattleResolvedEvent(new(Guid.NewGuid()), new(20), new(21), winner, loser, new(10), 0);

        var loserOwner = new OwnerComponent(loser);
        Zone[] zones = [
            new(new(11), [loserOwner, new ZoneRoleComponent(ZoneRole.Hand)]),
            new(new(12), [loserOwner, new ZoneRoleComponent(ZoneRole.Slot), new TemplateComponent(SlotTemplates.Discard)])
        ];
        var card = new Card(new(22), [new ZoneComponent(new(remainingCardZone))]);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Zone>())
            .Returns(zones);
        entities.Setup(x => x.Query<Card>())
            .Returns([card]);

        var turns = Mock.Of<IReadOnlyTurnAutomat>(x => x.ActivePlayer == loser, MockBehavior.Strict);
        var state = Mock.Of<IReadOnlyMatchState>(
            x => x.Entities == entities.Object && x.TurnAutomat == turns,
            MockBehavior.Strict);

        var events = new List<IMatchEvent>();
        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IMatchEvent>()))
            .Callback<IMatchEvent>(events.Add);

        var system = new VictorySystem();

        // Act
        system.OnEvent(battle, state, writer.Object);

        // Assert
        events.Should().Equal(new TurnEndedEvent(battle.MatchId, loser));
    }

    [Fact(DisplayName = "Finishes the match on victory.")]
    [Trait("Category", "Unit")]
    public void CanFinishGame()
    {
        // Arrange
        var won = new MatchWonEvent(new(Guid.NewGuid()), new(1));

        var statusChanges = 0;
        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.Setup(x => x.ChangeStatus(MatchStatus.Finished))
            .Callback(() => statusChanges++);

        var system = new VictorySystem();

        // Act
        system.OnEvent(won, state.Object);

        // Assert
        statusChanges.Should().Be(1);
    }

    [Fact(DisplayName = "Finishes the match on a draw.")]
    [Trait("Category", "Unit")]
    public void CanFinishDraw()
    {
        // Arrange
        var draw = new MatchDrawnEvent(new(Guid.NewGuid()));

        var statusChanges = 0;
        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.Setup(x => x.ChangeStatus(MatchStatus.Finished))
            .Callback(() => statusChanges++);

        var system = new VictorySystem();

        // Act
        system.OnEvent(draw, state.Object);

        // Assert
        statusChanges.Should().Be(1);
    }
}
