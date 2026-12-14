using Centuriin.CardGame.Core.Application.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests.Events;

public sealed class MatchRestoredEventTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var gameVersion = new MatchVersion(7);

        // Act
        var @event = new MatchRestoredEvent(matchId, gameVersion);

        // Assert
        @event.MatchId.Should().Be(matchId);
        @event.MatchVersion.Should().Be(gameVersion);
    }
}

