using Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.ECS.Systems;

public sealed class DefaultCardMovementSystemTests
{
    [Theory(DisplayName = "Moves the dealt card and applies the explicit position.")]
    [InlineData(0)]
    [InlineData(7)]
    [Trait("Category", "Unit")]
    public void CanApplyExplicitPosition(int position)
    {
        // Arrange
        var rank = new RankComponent(CardRank.Ace);

        var card = new Card(
            new(1),
            [
                new OwnerComponent(new(2)),
                new ZoneComponent(new(3)),
                new PositionComponent(9),
                rank
            ]);
        var ownerId = new EntityId(6);
        var zone = new Zone(new(5), [new OwnerComponent(ownerId)]);

        var deal = new CardDealtEvent(new(Guid.NewGuid()), card.Id, zone.Id, position);

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Get<Zone>(zone.Id))
            .Returns(new EditableEntity<Zone>(zone));
        entities.Setup(x => x.Get<Card>(card.Id))
            .Returns(new EditableEntity<Card>(card));

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var system = new DefaultCardMovementSystem();

        // Act
        system.OnEvent(deal, state.Object);

        // Assert
        card.Get<OwnerComponent>().CurrentOwnerId.Should().Be(ownerId);
        card.Get<ZoneComponent>().CurrentZoneId.Should().Be(zone.Id);
        card.Get<PositionComponent>().Position.Should().Be(position);
        card.Get<RankComponent>().Should().BeSameAs(rank);
    }

    [Fact(DisplayName = "Creates a zero position when the deal omits it.")]
    [Trait("Category", "Unit")]
    public void CanCreateImplicitZeroPosition()
    {
        // Arrange
        var card = new Card(new(1));
        var zone = new Zone(new(5), [new OwnerComponent(new(6))]);

        var deal = new CardDealtEvent(new(Guid.NewGuid()), card.Id, zone.Id);

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Get<Zone>(zone.Id))
            .Returns(new EditableEntity<Zone>(zone));
        entities.Setup(x => x.Get<Card>(card.Id))
            .Returns(new EditableEntity<Card>(card));

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var system = new DefaultCardMovementSystem();

        // Act
        system.OnEvent(deal, state.Object);

        // Assert
        card.Get<PositionComponent>().Position.Should().Be(0);
    }

    [Fact(DisplayName = "Replaces the previous position with implicit zero.")]
    [Trait("Category", "Unit")]
    public void CanReplacePositionWithImplicitZero()
    {
        // Arrange
        var card = new Card(new(1), [new PositionComponent(9)]);
        var zone = new Zone(new(5), [new OwnerComponent(new(6))]);

        var deal = new CardDealtEvent(new(Guid.NewGuid()), card.Id, zone.Id);

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Get<Zone>(zone.Id))
            .Returns(new EditableEntity<Zone>(zone));
        entities.Setup(x => x.Get<Card>(card.Id))
            .Returns(new EditableEntity<Card>(card));

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var system = new DefaultCardMovementSystem();

        // Act
        system.OnEvent(deal, state.Object);

        // Assert
        card.Get<PositionComponent>().Position.Should().Be(0);
    }

    [Fact(DisplayName = "Cannot move a card before locating its destination zone.")]
    [Trait("Category", "Unit")]
    public void CanNotMoveToMissingZone()
    {
        // Arrange
        var @event = new CardDealtEvent(new(Guid.NewGuid()), new(1), new(99));

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Get<Zone>(@event.NewZoneId))
            .Throws<InvalidOperationException>();

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var system = new DefaultCardMovementSystem();

        // Act
        var exception = Record.Exception(() =>
            system.OnEvent(@event, state.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Cannot move a card without an event.")]
    [Trait("Category", "Unit")]
    public void CanNotHandleWithoutEvent()
    {
        // Act
        var exception = Record.Exception(() =>
            new DefaultCardMovementSystem().OnEvent(null!, Mock.Of<IMatchState>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot move a card without match state.")]
    [Trait("Category", "Unit")]
    public void CanNotHandleWithoutState()
    {
        // Act
        var exception = Record.Exception(() =>
            new DefaultCardMovementSystem().OnEvent(
                new CardDealtEvent(
                    new(Guid.NewGuid()),
                    new(1),
                    new(2)),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
