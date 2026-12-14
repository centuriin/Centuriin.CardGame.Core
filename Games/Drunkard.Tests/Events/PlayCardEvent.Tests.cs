using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine.Models;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Events;

public sealed class PlayCardEventTests
{
    [Fact(DisplayName = "Records the player and match.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var playerId = new PlayerId(Guid.NewGuid());

        // Act
        var @event = new PlayCardEvent(matchId, playerId);

        // Assert
        @event.MatchId.Should().Be(matchId);
        @event.PlayerId.Should().Be(playerId);
    }
}
