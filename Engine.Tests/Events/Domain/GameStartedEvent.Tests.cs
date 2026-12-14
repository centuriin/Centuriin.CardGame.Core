using Centuriin.CardGame.Core.Engine.Events.Domain;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Tests.Events.Domain;

public sealed class GameStartedEventTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        // Act
        var @event = new MatchStartedEvent(matchId);

        // Assert
        @event.MatchId.Should().Be(matchId);
    }
}

