using Centuriin.CardGame.Core.Application.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests.Events;

public sealed class NewMatchEventsBatchCreatedEventTests
{
    [Fact(DisplayName = "Can be created with the match and batch version.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var version = new MatchVersion(1);

        var batch = new Mock<IMatchEventsBatch>(MockBehavior.Strict);
        batch.Setup(x => x.MatchVersion)
            .Returns(version);

        // Act
        var @event = new NewMatchEventsBatchCreatedEvent(matchId, batch.Object);

        // Assert
        @event.MatchId.Should().Be(matchId);
        @event.Batch.Should().BeSameAs(batch.Object);
        @event.MatchVersion.Should().Be(version);
    }

    [Fact(DisplayName = "Cannot be created without a batch.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutBatch()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        // Act
        var exception = Record.Exception(() =>
            new NewMatchEventsBatchCreatedEvent(matchId, null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}

