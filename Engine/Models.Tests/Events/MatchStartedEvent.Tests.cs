using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Events;

public sealed class MatchStartedEventTests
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

