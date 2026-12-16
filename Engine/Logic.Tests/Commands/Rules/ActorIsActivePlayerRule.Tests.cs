using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Commands.Rules;

public sealed class ActorIsActivePlayerRuleTests
{
    [Fact(DisplayName = "Can create an active player rule.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var exception = Record.Exception(() => new ActorIsActivePlayerRule());

        // Assert
        exception.Should().BeNull();
    }

    [Theory(DisplayName = "Checks whether the actor is the active player.")]
    [InlineData(0, CommandReason.NONE, true)]
    [InlineData(2, CommandReason.NOT_ACTIVE_PLAYER, false)]
    [Trait("Category", "Unit")]
    public void CanCheckActivePlayer(
        int activePlayerId,
        int statusCode,
        bool isValid)
    {
        // Arrange
        var actor = new PlayerId(Guid.NewGuid());

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.Actor)
            .Returns(actor);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns(
            [
                new(EntityId.Default, [new PlayerIdentifierComponent(actor)]),
                new(new(2), [new PlayerIdentifierComponent(new(Guid.NewGuid()))])
            ]);

        var turns = new Mock<IReadOnlyTurnAutomat>(MockBehavior.Strict);
        turns.SetupGet(x => x.ActivePlayer)
            .Returns(new EntityId(activePlayerId));

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);
        state.SetupGet(x => x.TurnAutomat)
            .Returns(turns.Object);

        // Act
        var result = ((ICommandRule)new ActorIsActivePlayerRule())
            .Check(command.Object, state.Object);

        // Assert
        result.StatusCode.Should().Be(statusCode);
        result.IsValid.Should().Be(isValid);
    }

    [Fact(DisplayName = "Rejects an unknown actor without reading the turn queue.")]
    [Trait("Category", "Unit")]
    public void CanRejectUnknownActor()
    {
        // Arrange
        var actor = new PlayerId(Guid.NewGuid());

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.Actor)
            .Returns(actor);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns(
            [
                new(new(1), [new PlayerIdentifierComponent(new(Guid.NewGuid()))]),
                new(new(2), [])
            ]);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        // Act
        var result = ((ICommandRule)new ActorIsActivePlayerRule())
            .Check(command.Object, state.Object);

        // Assert
        result.StatusCode.Should().Be(CommandReason.UNKNOWN_ACTOR);
    }

    [Fact(DisplayName = "Fails on duplicate actors before reading the turn queue.")]
    [Trait("Category", "Unit")]
    public void CanNotCheckDuplicateActor()
    {
        // Arrange
        var actor = new PlayerId(Guid.NewGuid());

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.Actor)
            .Returns(actor);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns(
            [
                new(new(1), [new PlayerIdentifierComponent(actor)]),
                new(new(2), [new PlayerIdentifierComponent(actor)])
            ]);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        // Act
        var exception = Record.Exception(() =>
            ((ICommandRule)new ActorIsActivePlayerRule())
                .Check(command.Object, state.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Propagates an empty turn queue failure for a known actor.")]
    [Trait("Category", "Unit")]
    public void CanNotCheckWithEmptyTurnQueue()
    {
        // Arrange
        var actor = new PlayerId(Guid.NewGuid());

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.Actor)
            .Returns(actor);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns(
            [
                new(new(1), [new PlayerIdentifierComponent(actor)])
            ]);

        var turns = new Mock<IReadOnlyTurnAutomat>(MockBehavior.Strict);
        turns.SetupGet(x => x.ActivePlayer)
            .Throws<InvalidOperationException>();

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);
        state.SetupGet(x => x.TurnAutomat)
            .Returns(turns.Object);

        // Act
        var exception = Record.Exception(() =>
            ((ICommandRule)new ActorIsActivePlayerRule())
                .Check(command.Object, state.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Requires a command.")]
    [Trait("Category", "Unit")]
    public void CanNotCheckWithoutCommand()
    {
        // Arrange
        var rule = new ActorIsActivePlayerRule();

        // Act
        var exception = Record.Exception(() => 
            rule.Check(null!, Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires match state.")]
    [Trait("Category", "Unit")]
    public void CanNotCheckWithoutGameState()
    {
        // Arrange
        var rule = new ActorIsActivePlayerRule();

        // Act
        var exception = Record.Exception(() => 
            rule.Check(Mock.Of<ICommand>(MockBehavior.Strict), null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
