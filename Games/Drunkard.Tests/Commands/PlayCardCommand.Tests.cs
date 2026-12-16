using Centuriin.CardGame.Core.Drunkard.Commands;
using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Commands;

public sealed class PlayCardCommandTests
{
    [Fact(DisplayName = "Stores the match and actor identifiers.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var actor = new PlayerId(Guid.NewGuid());

        // Act
        var command = new PlayCardCommand(matchId, actor);

        // Assert
        command.MatchId.Should().Be(matchId);
        command.Actor.Should().Be(actor);
    }

    [Theory(DisplayName = "Allows only the active player to play a card.")]
    [InlineData(true, CommandReason.NONE)]
    [InlineData(false, CommandReason.NOT_ACTIVE_PLAYER)]
    [Trait("Category", "Unit")]
    public void CanAuthorizeOnlyActiveParticipant(bool actorIsActive, int statusCode)
    {
        // Arrange
        var firstActor = new PlayerId(Guid.NewGuid());
        var secondActor = new PlayerId(Guid.NewGuid());
        var first = new Player(new(1), [new PlayerIdentifierComponent(firstActor)]);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([first, new(new(2), [new PlayerIdentifierComponent(secondActor)])]);

        var turns = new Mock<IReadOnlyTurnAutomat>(MockBehavior.Strict);
        turns.SetupGet(x => x.ActivePlayer)
            .Returns(first.Id);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);
        state.SetupGet(x => x.TurnAutomat)
            .Returns(turns.Object);

        // Act
        var result = new ActorIsActivePlayerRule()
            .Check(
                new PlayCardCommand(
                    new(Guid.NewGuid()),
                    actorIsActive ? firstActor : secondActor),
                state.Object);

        // Assert
        result.StatusCode.Should().Be(statusCode);
    }

    [Fact(DisplayName = "Rejects an unregistered system actor.")]
    [Trait("Category", "Unit")]
    public void RejectsUnregisteredSystemActor()
    {
        // Arrange
        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([new(new(1), [new PlayerIdentifierComponent(new(Guid.NewGuid()))])]);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        // Act
        var result = new ActorIsActivePlayerRule()
            .Check(
                new PlayCardCommand(new(Guid.NewGuid()), PlayerId.System),
                state.Object);

        // Assert
        result.StatusCode.Should().Be(CommandReason.UNKNOWN_ACTOR);
    }
}
