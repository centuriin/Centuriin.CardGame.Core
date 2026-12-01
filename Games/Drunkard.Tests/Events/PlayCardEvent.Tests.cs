using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Events;

public sealed class PlayCardEventTests
{
    [Fact(DisplayName = "Records the player and game.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var playerId = new PlayerId(Guid.NewGuid());

        // Act
        var @event = new PlayCardEvent(gameId, playerId);

        // Assert
        @event.GameId.Should().Be(gameId);
        @event.PlayerId.Should().Be(playerId);
    }
}
