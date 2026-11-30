using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Events.Domain;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Tests.Events.Domain;

public sealed class OrderedCardDealtEventTests
{
    [Fact(DisplayName = "Can record a dealt card, its destination zone, and its position.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var cardId = new EntityId(1);
        var zoneId = new EntityId(2);

        // Act
        var @event = new OrderedCardDealtEvent(gameId, cardId, zoneId, Position: 6);

        // Assert
        @event.GameId.Should().Be(gameId);
        @event.CardId.Should().Be(cardId);
        @event.NewZoneId.Should().Be(zoneId);
        @event.Position.Should().Be(6);
    }
}
