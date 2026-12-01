using Centuriin.CardGame.Core.Drunkard.Commands;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Commands.Rules;
using Centuriin.CardGame.Core.Engine.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Root.State;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Validation;

public sealed class PlayCardActorRuleTests
{
    [Theory(DisplayName = "Can authorize the active participant to play a card.")]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Category", "Unit")]
    public void CanAuthorizeOnlyActiveParticipant(bool actorIsActive)
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var first = new EntityId(81);
        var second = new EntityId(73);
        var firstActor = new PlayerId(Guid.NewGuid());
        var secondActor = new PlayerId(Guid.NewGuid());
        var participantRole = new PlayerRoleComponent(PlayerRole.Participant);
        var state = new GameState(new TurnAutomat());
        state.Entities.Add(new Player(first, [new PlayerIdentifierComponent(firstActor), participantRole]));
        state.Entities.Add(new Player(second, [new PlayerIdentifierComponent(secondActor), participantRole]));
        state.TurnAutomat.SetCycle([first, second]);

        var command = new PlayCardCommand(gameId, actorIsActive ? firstActor : secondActor);
        var rule = new ActorIsActivePlayerRule();

        // Act
        var result = rule.Check(command, state);

        // Assert
        result.Should().Be(actorIsActive);
        state.TurnAutomat.GetEnumerable().Should().Equal(first, second);
    }

    [Fact(DisplayName = "Rejects an unregistered system actor when checking who can play a card.")]
    [Trait("Category", "Unit")]
    public void ThrowsForUnregisteredSystemActor()
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var player = new EntityId(81);
        var actor = new PlayerId(Guid.NewGuid());

        var participantRole = new PlayerRoleComponent(PlayerRole.Participant);
        var state = new GameState(new TurnAutomat());
        state.Entities.Add(new Player(player, [new PlayerIdentifierComponent(actor), participantRole]));
        state.TurnAutomat.SetCycle([player]);

        var command = new PlayCardCommand(gameId, PlayerId.System);
        var rule = new ActorIsActivePlayerRule();

        // Act
        var exception = Record.Exception(() => rule.Check(command, state));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }
}
