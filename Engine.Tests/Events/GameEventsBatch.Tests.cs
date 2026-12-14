using System.Collections;

using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Tests.Events;

public sealed class GameEventsBatchTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var version = new MatchVersion(5);

        IMatchEvent[] events = [new MatchStartedEvent(new MatchId(Guid.NewGuid()))];

        // Act
        var batch = new MatchEventsBatch(version, events);

        // Assert
        batch.MatchVersion.Should().Be(version);
        batch.Events.Should().Equal(events);
    }

    [Fact(DisplayName = "Cannot be created without events.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutEvents()
    {
        // Arrange
        var version = new MatchVersion(5);

        // Act
        var exception = Record.Exception(() =>
            new MatchEventsBatch(version, null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can enumerate events in their original order.")]
    [Trait("Category", "Unit")]
    public void CanEnumerateEventsInOrder()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        IMatchEvent[] events =
        [
            new MatchStartedEvent(matchId),
            new TurnStartedEvent(matchId, new EntityId(1)),
            new TurnEndedEvent(matchId, new EntityId(1))
        ];

        var batch = new MatchEventsBatch(new MatchVersion(3), events);

        // Act
        var result = batch.ToArray();

        // Assert
        result.Should().Equal(events);
    }

    [Fact(DisplayName = "Can enumerate events through the non-generic interface.")]
    [Trait("Category", "Unit")]
    public void CanEnumerateEventsThroughNonGenericInterface()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        IMatchEvent[] events =
        [
            new MatchStartedEvent(matchId),
            new TurnStartedEvent(matchId, new EntityId(1))
        ];

        IEnumerable batch = new MatchEventsBatch(new MatchVersion(2), events);

        var result = new List<IMatchEvent>();

        // Act
        foreach (IMatchEvent @event in batch)
        {
            result.Add(@event);
        }

        // Assert
        result.Should().Equal(events);
    }

    [Fact(DisplayName = "Can enumerate an empty batch.")]
    [Trait("Category", "Unit")]
    public void CanEnumerateEmptyBatch()
    {
        // Arrange
        var batch = new MatchEventsBatch(MatchVersion.Default, []);

        // Act
        var result = batch.ToArray();

        // Assert
        result.Should().BeEmpty();
        batch.Events.Should().BeEmpty();
    }
}
