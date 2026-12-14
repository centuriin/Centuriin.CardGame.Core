using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Events;

public sealed class TurnStartedEventTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var playerId = new EntityId(3);

        // Act
        var @event = new TurnStartedEvent(matchId, playerId);

        // Assert
        @event.MatchId.Should().Be(matchId);
        @event.PlayerId.Should().Be(playerId);
    }
}

