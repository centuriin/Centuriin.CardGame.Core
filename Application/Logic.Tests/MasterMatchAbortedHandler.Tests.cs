using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

public sealed class MasterMatchAbortedHandlerTests
{
    [Fact(DisplayName = "Accepts a matches repository.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var handler = new MasterMatchAbortedHandler(
            Mock.Of<IMatchesRepository>(MockBehavior.Strict));

        // Assert
        handler.Should().NotBeNull();
    }

    [Fact(DisplayName = "Requires a matches repository.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutMatchesRepository()
    {
        // Act
        var exception = Record.Exception(() => new MasterMatchAbortedHandler(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Completes after storing the aborted status once.")]
    [Trait("Category", "Unit")]
    public async Task RecordsAbortedStatusAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var write = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var writeCalls = 0;

        var repository = new Mock<IMatchesRepository>(MockBehavior.Strict);
        repository.Setup(x => x.UpdateStatusAsync(matchId, MatchStatus.Aborted, token))
            .Callback(() => writeCalls++)
            .Returns(write.Task);

        var handler = new MasterMatchAbortedHandler(repository.Object);

        // Act
        var handling = handler.HandleAsync(new MatchAbortedEvent(matchId, new(7)), token);
        var completedBeforeWrite = handling.IsCompleted;
        write.SetResult();
        await handling.WaitAsync(token);

        // Assert
        completedBeforeWrite.Should().BeFalse();
        writeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Requires an abort event.")]
    [Trait("Category", "Unit")]
    public async Task RejectsMissingEventAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var handler = new MasterMatchAbortedHandler(
            Mock.Of<IMatchesRepository>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            handler.HandleAsync(null!, token));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Propagates a status write failure.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesStatusWriteFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var repository = new Mock<IMatchesRepository>(MockBehavior.Strict);
        repository.Setup(x => x.UpdateStatusAsync(matchId, MatchStatus.Aborted, token))
            .Throws<IOException>();

        var handler = new MasterMatchAbortedHandler(repository.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            handler.HandleAsync(new MatchAbortedEvent(matchId, new(7)), token));

        // Assert
        exception.Should().BeOfType<IOException>();
    }
}
