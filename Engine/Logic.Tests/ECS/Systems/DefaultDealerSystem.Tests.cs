using Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.ECS.Systems;

public sealed class DefaultDealerSystemTests
{
    [Fact(DisplayName = "Can create.")]
    [Trait("Category", "Unit")]
    public void CanCreate()
    {
        // Act
        var exception = Record.Exception(() =>
            new DefaultDealerSystem(Mock.Of<IRandomProvider>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeNull();
    }

    [Fact(DisplayName = "Can not create without random provider.")]
    [Trait("Category", "Unit")]
    public void CanNotCreateWithoutRandomProvider()
    {
        // Act
        var exception = Record.Exception(() =>
            new DefaultDealerSystem(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can deal cards from each zone owner's deck and fall back to the shared deck.")]
    [Trait("Category", "Unit")]
    public void CanDealFromOwnerAndSharedDecks()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        Card[] cards = [
            new(new(1), [new OwnerComponent(new(10))]),
            new(new(2), [new OwnerComponent(new(10))]),
            new(new(3), [new OwnerComponent(EntityId.Default)]),
            new(new(4), [new OwnerComponent(EntityId.Default)])
        ];

        Zone[] zones = [
            new(new(20), [new OwnerComponent(new(10)), new HasPrimaryCards(2)]),
            new(new(21), [new OwnerComponent(new(11)), new HasPrimaryCards(2)])
        ];

        var events = new List<CardDealtEvent>();

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Card>())
            .Returns(cards);
        entities.Setup(x => x.Query<Zone>())
            .Returns(zones);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<CardDealtEvent>()))
            .Callback<IMatchEvent>(e => events.Add((CardDealtEvent)e));

        var randomProvider = new Mock<IRandomProvider>(MockBehavior.Strict);
        randomProvider.Setup(x => x.Shuffle(
                It.IsAny<IEnumerable<EntityId>>()))
            .Returns((IEnumerable<EntityId> input) => input);

        var system = new DefaultDealerSystem(randomProvider.Object);

        // Act
        system.OnEvent(new MatchStartedEvent(matchId), state.Object, writer.Object);
        var firstHand = events.Where(e => e.NewZoneId == new EntityId(20))
            .Select(e => e.CardId)
            .ToArray();
        var secondHand = events.Where(e => e.NewZoneId == new EntityId(21))
            .Select(e => e.CardId)
            .ToArray();

        // Assert
        events.Should().HaveCount(4);
        events.Should().OnlyContain(e => e.MatchId == matchId);
        events.Should().OnlyContain(e => e.Position == 0);
        firstHand.Should().BeEquivalentTo(new EntityId[] { new(1), new(2) });
        secondHand.Should().BeEquivalentTo(new EntityId[] { new(3), new(4) });
        cards[2].Get<OwnerComponent>().CurrentOwnerId.Should().Be(EntityId.Default);
    }

    [Fact(DisplayName = "Can distribute a shared deck to several zones without dealing a card twice.")]
    [Trait("Category", "Unit")]
    public void CanDealSharedDeckWithoutDuplicates()
    {
        // Arrange
        Card[] cards = [
            new(new(1), [new OwnerComponent(EntityId.Default)]),
            new(new(2), [new OwnerComponent(EntityId.Default)]),
            new(new(3), [new OwnerComponent(EntityId.Default)]),
            new(new(4), [new OwnerComponent(EntityId.Default)]),
            new(new(5), [new OwnerComponent(EntityId.Default)]),
            new(new(6), [new OwnerComponent(EntityId.Default)])
        ];

        Zone[] zones = [
            new(new(20), [new OwnerComponent(new(10)), new HasPrimaryCards(2)]),
            new(new(21), [new OwnerComponent(new(11)), new HasPrimaryCards(2)])
        ];

        var events = new List<CardDealtEvent>();

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Card>())
            .Returns(cards);
        entities.Setup(x => x.Query<Zone>())
            .Returns(zones);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<CardDealtEvent>()))
            .Callback<IMatchEvent>(e => events.Add((CardDealtEvent)e));

        var randomProvider = new Mock<IRandomProvider>(MockBehavior.Strict);
        randomProvider.Setup(x => x.Shuffle(
                It.IsAny<IEnumerable<EntityId>>()))
            .Returns((IEnumerable<EntityId> input) => input);

        var system = new DefaultDealerSystem(randomProvider.Object);

        // Act
        system.OnEvent(new MatchStartedEvent(new(Guid.NewGuid())), state.Object, writer.Object);
        var dealtCards = events.Select(e => e.CardId).ToArray();
        var firstHandCount = events.Count(e => e.NewZoneId == new EntityId(20));
        var secondHandCount = events.Count(e => e.NewZoneId == new EntityId(21));

        // Assert
        dealtCards.Should().OnlyHaveUniqueItems().And.HaveCount(4);
        events.Should().OnlyContain(e => e.Position == 0);
        events.Should().OnlyContain(e => e.CardId.Value >= 1 && e.CardId.Value <= 6);
        firstHandCount.Should().Be(2);
        secondHandCount.Should().Be(2);
    }

    [Fact(DisplayName = "Can ignore zones that do not request initial cards.")]
    [Trait("Category", "Unit")]
    public void CanIgnoreZonesWithoutInitialCards()
    {
        // Arrange
        Zone[] zones = [new(new(1), [new OwnerComponent(new(2))])];

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Card>())
            .Returns([]);
        entities.Setup(x => x.Query<Zone>())
            .Returns(zones);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var randomProvider = new Mock<IRandomProvider>(MockBehavior.Strict);
        randomProvider.Setup(x => x.Shuffle(
                It.IsAny<IEnumerable<EntityId>>()))
            .Returns((IEnumerable<EntityId> input) => input);

        var system = new DefaultDealerSystem(randomProvider.Object);

        // Act
        var exception = Record.Exception(() =>
            system.OnEvent(
                new MatchStartedEvent(new(Guid.NewGuid())),
                state.Object,
                Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeNull();
    }

    [Fact(DisplayName = "Cannot deal more cards than are available in a deck.")]
    [Trait("Category", "Unit")]
    public void CanNotDealMoreThanAvailable()
    {
        // Arrange
        Card[] cards = [new(new(1), [new OwnerComponent(EntityId.Default)])];

        Zone[] zones = [new(new(20), [new OwnerComponent(new(10)), new HasPrimaryCards(2)])];

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Card>())
            .Returns(cards);
        entities.Setup(x => x.Query<Zone>())
            .Returns(zones);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<CardDealtEvent>()));

        var randomProvider = new Mock<IRandomProvider>(MockBehavior.Strict);
        randomProvider.Setup(x => x.Shuffle(
                It.IsAny<IEnumerable<EntityId>>()))
            .Returns((IEnumerable<EntityId> input) => input);

        var system = new DefaultDealerSystem(randomProvider.Object);

        // Act
        var exception = Record.Exception(() =>
            system.OnEvent(
                new MatchStartedEvent(new(Guid.NewGuid())),
                state.Object,
                writer.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Cannot deal cards without an event.")]
    [Trait("Category", "Unit")]
    public void CanNotHandleWithoutEvent()
    {
        // Arrange
        var system = new DefaultDealerSystem(
            Mock.Of<IRandomProvider>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            system.OnEvent(
                null!,
                Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict),
                Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot deal cards without match state.")]
    [Trait("Category", "Unit")]
    public void CanNotHandleWithoutState()
    {
        // Arrange
        var system = new DefaultDealerSystem(
            Mock.Of<IRandomProvider>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            system.OnEvent(
                new MatchStartedEvent(new(Guid.NewGuid())),
                null!,
                Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot deal cards without an event writer.")]
    [Trait("Category", "Unit")]
    public void CanNotHandleWithoutWriter()
    {
        // Arrange
        var system = new DefaultDealerSystem(
            Mock.Of<IRandomProvider>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            system.OnEvent(
                new MatchStartedEvent(new(Guid.NewGuid())),
                Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
