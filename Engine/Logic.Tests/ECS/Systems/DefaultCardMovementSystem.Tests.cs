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
    [Fact(DisplayName = "Can move a card to a zone and assign the zone owner while preserving other components.")]
    [Trait("Category", "Unit")]
    public void CanMoveCardToZone()
    {
        // Arrange
        var rank = new RankComponent(CardRank.Ace);

        var card = new Card(new(1), [new OwnerComponent(new(2)), new ZoneComponent(new(3)), rank]);

        var zone = new Zone(new(5), [new OwnerComponent(new(6))]);

        var @event = new CardDealtEvent(new(Guid.NewGuid()), card.Id, zone.Id);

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
        system.OnEvent(@event, state.Object);

        // Assert
        card.Get<OwnerComponent>().CurrentOwnerId.Should().Be(new EntityId(6));
        card.Get<ZoneComponent>().CurrentZoneId.Should().Be(zone.Id);
        card.Get<RankComponent>().Should().BeSameAs(rank);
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
