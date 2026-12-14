using Centuriin.CardGame.Core.Drunkard.Commands;
using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models;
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
    [Theory(DisplayName = "Allows only the active player to play a card.")]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Category", "Unit")]
    public void CanAuthorizeOnlyActiveParticipant(bool actorIsActive)
    {
        // Arrange
        var firstActor = new PlayerId(Guid.NewGuid());
        var secondActor = new PlayerId(Guid.NewGuid());

        var first = new Player(new(1), [new PlayerIdentifierComponent(firstActor)]);
        var second = new Player(new(2), [new PlayerIdentifierComponent(secondActor)]);
        var command = new PlayCardCommand(new(Guid.NewGuid()), actorIsActive ? firstActor : secondActor);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([first, second]);

        var turns = Mock.Of<ITurnAutomat>(x => x.ActivePlayer == first.Id, MockBehavior.Strict);
        var state = Mock.Of<IReadOnlyMatchState>(
            x => x.Entities == entities.Object && x.TurnAutomat == turns,
            MockBehavior.Strict);

        var rule = new ActorIsActivePlayerRule();

        // Act
        var result = rule.Check(command, state);

        // Assert
        result.Should().Be(actorIsActive);
    }

    [Fact(DisplayName = "Rejects an unregistered system actor.")]
    [Trait("Category", "Unit")]
    public void ThrowsForUnregisteredSystemActor()
    {
        // Arrange
        var player = new Player(new(1), [new PlayerIdentifierComponent(new(Guid.NewGuid()))]);
        var command = new PlayCardCommand(new(Guid.NewGuid()), PlayerId.System);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([player]);

        var state = Mock.Of<IReadOnlyMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var rule = new ActorIsActivePlayerRule();

        // Act
        var exception = Record.Exception(() => rule.Check(command, state));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }
}
