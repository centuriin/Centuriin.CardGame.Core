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
    [Theory(DisplayName = "Can validate a command by comparing its external actor identifier with the active entity.")]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Category", "Unit")]
    public void CanCheckActivePlayer(bool actorIsActive)
    {
        // Arrange
        var actor = new PlayerId(Guid.NewGuid());

        Player[] players = [
            new(new(1), [new PlayerIdentifierComponent(actor)]),
            new(new(2), [new PlayerIdentifierComponent(new(Guid.NewGuid()))])
        ];

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.Actor)
            .Returns(actor);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns(players);

        var automat = new Mock<IReadOnlyTurnAutomat>(MockBehavior.Strict);
        automat.SetupGet(x => x.ActivePlayer)
            .Returns(new EntityId(actorIsActive ? 1 : 2));

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);
        state.SetupGet(x => x.TurnAutomat)
            .Returns(automat.Object);

        ICommandRule rule = new ActorIsActivePlayerRule();

        // Act
        var result = rule.Check(command.Object, state.Object);

        // Assert
        result.Should().Be(actorIsActive);
    }

    [Theory(DisplayName = "Requires exactly one player entity for the command actor.")]
    [InlineData(0)]
    [InlineData(2)]
    [Trait("Category", "Unit")]
    public void CanNotCheckWithAmbiguousOrMissingActor(int matchingPlayers)
    {
        // Arrange
        var actor = new PlayerId(Guid.NewGuid());
        var otherActor = new PlayerId(Guid.NewGuid());
        var otherPlayer = new Player(new(1), [new PlayerIdentifierComponent(otherActor)]);
        var players = Enumerable.Range(2, matchingPlayers)
            .Select(id => new Player(new(id), [new PlayerIdentifierComponent(actor)]))
            .Prepend(otherPlayer)
            .ToArray();

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.Actor)
            .Returns(actor);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns(players);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var rule = new ActorIsActivePlayerRule();

        // Act
        var exception = Record.Exception(() => rule.Check(command.Object, state.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Cannot check the active player without match state.")]
    [Trait("Category", "Unit")]
    public void CanNotCheckWithoutGameState()
    {
        // Arrange
        var command = Mock.Of<ICommand>(MockBehavior.Strict);

        var rule = new ActorIsActivePlayerRule();

        // Act
        var exception = Record.Exception(() =>
            rule.Check(command, null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
