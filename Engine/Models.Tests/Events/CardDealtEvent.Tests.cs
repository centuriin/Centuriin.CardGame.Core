using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Events;

public sealed class CardDealtEventTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var cardId = new EntityId(1);
        var zoneId = new EntityId(2);
        var position = 2;

        // Act
        var @event = new CardDealtEvent(matchId, cardId, zoneId, position);

        // Assert
        @event.MatchId.Should().Be(matchId);
        @event.CardId.Should().Be(cardId);
        @event.NewZoneId.Should().Be(zoneId);
        @event.Position.Should().Be(position);
    }

    [Fact(DisplayName = "Can be created without position.")]
    [Trait("Category", "Unit")]
    public void CanBeCreatedWithoutPosition()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var cardId = new EntityId(1);
        var zoneId = new EntityId(2);

        // Act
        var @event = new CardDealtEvent(matchId, cardId, zoneId);

        // Assert
        @event.MatchId.Should().Be(matchId);
        @event.CardId.Should().Be(cardId);
        @event.NewZoneId.Should().Be(zoneId);
        @event.Position.Should().Be(0);
    }
}

