using Centuriin.CardGame.Core.Engine.Models.Engine.Results;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Engine.Results;

public sealed class ExecutedResultTests
{
    [Fact(DisplayName = "Can be created with an event batch and its version.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var version = new MatchVersion(3);

        var batch = new Mock<IMatchEventsBatch>(MockBehavior.Strict);
        batch.SetupGet(x => x.MatchVersion)
            .Returns(version);

        // Act
        var result = new ExecutedResult(batch.Object);

        // Assert
        result.Batch.Should().BeSameAs(batch.Object);
        result.MatchVersion.Should().Be(version);
    }

    [Fact(DisplayName = "Can expose the applied events in their original order.")]
    [Trait("Category", "Unit")]
    public void CanExposeAppliedEvents()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var version = new MatchVersion(3);
        IMatchEvent[] events =
        [
            new TurnEndedEvent(matchId, new(1)),
            new TurnStartedEvent(matchId, new(2))
        ];
        var batch = new MatchEventsBatch(version, events);

        // Act
        var result = new ExecutedResult(batch);

        // Assert
        ((IEngineResult)result).MatchVersion.Should().Be(version);
        result.Batch.Should().Equal(events);
    }

    [Fact(DisplayName = "Can carry an empty event batch with its assigned version.")]
    [Trait("Category", "Unit")]
    public void CanBeCreatedWithEmptyBatch()
    {
        // Arrange
        var version = new MatchVersion(3);
        var batch = new MatchEventsBatch(version, []);

        // Act
        var result = new ExecutedResult(batch);

        // Assert
        result.MatchVersion.Should().Be(version);
        result.Batch.Should().BeEmpty();
    }

    [Fact(DisplayName = "Cannot be created without an event batch.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutBatch()
    {
        // Act
        var exception = Record.Exception(() =>
            new ExecutedResult(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
