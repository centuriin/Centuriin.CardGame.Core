using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

using IMatchDispatcher = IApplicationDispatcher<IMatchApplicationEvent>;

public sealed class MasterMatchEngineFailedHandlerTests
{
    [Fact(DisplayName = "Can be created with a matches repository and a dispatcher.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var handler = new MasterMatchEngineFailedHandler(
            Mock.Of<IMatchesRepository>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict));

        // Assert
        handler.Should().NotBeNull();
    }

    [Fact(DisplayName = "Cannot be created without a matches repository.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutMatchesRepository()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchEngineFailedHandler(
                null!,
                Mock.Of<IMatchDispatcher>(MockBehavior.Strict)));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a dispatcher.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutDispatcher()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatchEngineFailedHandler(
                Mock.Of<IMatchesRepository>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can await the aborted status write before publishing the confirmed abort.")]
    [Trait("Category", "Unit")]
    public async Task CanPublishConfirmedAbortAfterStatusWriteAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var failure = new MatchEngineFailedEvent(
            new(Guid.NewGuid()),
            new(7),
            new(Guid.NewGuid()),
            new EngineException("The master engine failed."));
        var write = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var publishing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var publication = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var writeCalls = 0;
        var repository = new Mock<IMatchesRepository>(MockBehavior.Strict);
        repository.Setup(x => x.UpdateStatusAsync(failure.MatchId, MatchStatus.Aborted, token))
            .Callback(() => writeCalls++)
            .Returns(write.Task);

        var published = new List<MatchAbortedEvent>();
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                new MatchAbortedEvent(failure.MatchId, failure.MatchVersion),
                token))
            .Callback<MatchAbortedEvent, CancellationToken>((message, _) =>
            {
                published.Add(message);
                publishing.TrySetResult();
            })
            .Returns(publication.Task);

        var handler = new MasterMatchEngineFailedHandler(repository.Object, dispatcher.Object);

        // Act
        var handling = handler.HandleAsync(failure, token);
        var publishedBeforeWrite = publishing.Task.IsCompleted;
        write.SetResult();
        await Task.WhenAny(publishing.Task, handling).WaitAsync(token);
        var completedBeforePublication = handling.IsCompleted;
        publication.SetResult();
        await handling.WaitAsync(token);

        // Assert
        publishedBeforeWrite.Should().BeFalse();
        completedBeforePublication.Should().BeFalse();
        writeCalls.Should().Be(1);
        published.Should().Equal(new MatchAbortedEvent(failure.MatchId, failure.MatchVersion));
    }

    [Fact(DisplayName = "Cannot handle a missing engine failure event.")]
    [Trait("Category", "Unit")]
    public async Task CannotHandleWithoutEngineFailureEventAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var handler = new MasterMatchEngineFailedHandler(
            Mock.Of<IMatchesRepository>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() => handler.HandleAsync(null!, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot publish a confirmed abort when the status write fails.")]
    [Trait("Category", "Unit")]
    public async Task CannotPublishConfirmedAbortAfterStatusWriteFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var failure = new MatchEngineFailedEvent(
            new(Guid.NewGuid()),
            new(7),
            new(Guid.NewGuid()),
            new EngineException("The master engine failed."));
        var writeFailure = new IOException("Could not save the aborted status.");

        var repository = new Mock<IMatchesRepository>(MockBehavior.Strict);
        repository.Setup(x => x.UpdateStatusAsync(failure.MatchId, MatchStatus.Aborted, token))
            .Returns(Task.FromException(writeFailure));

        var handler = new MasterMatchEngineFailedHandler(
            repository.Object,
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() => handler.HandleAsync(failure, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<IOException>()
            .Which.Should().BeSameAs(writeFailure);
    }
}
