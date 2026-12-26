using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Models;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

using IMatchDispatcher = IApplicationDispatcher<IMatchApplicationEvent>;

public sealed class ReplicaMatchEngineFailedHandlerTests
{
    [Fact(DisplayName = "Can be created with a dispatcher.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var handler = new ReplicaMatchEngineFailedHandler(Mock.Of<IMatchDispatcher>(MockBehavior.Strict));

        // Assert
        handler.Should().NotBeNull();
    }

    [Fact(DisplayName = "Cannot be created without a dispatcher.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutDispatcher()
    {
        // Act
        var exception = Record.Exception(() => new ReplicaMatchEngineFailedHandler(null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can request that the replica leave after a local engine failure.")]
    [Trait("Category", "Unit")]
    public async Task CanRequestReplicaLeaveAfterEngineFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var failure = new MatchEngineFailedEvent(
            new(Guid.NewGuid()),
            new(7),
            new(Guid.NewGuid()),
            new EngineException("The replica engine failed."));
        var publication = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var published = new List<MatchLeaveRequestedEvent>();
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                new MatchLeaveRequestedEvent(failure.MatchId, failure.MatchVersion),
                token))
            .Callback<MatchLeaveRequestedEvent, CancellationToken>((message, _) =>
                published.Add(message))
            .Returns(publication.Task);

        var handler = new ReplicaMatchEngineFailedHandler(dispatcher.Object);

        // Act
        var handling = handler.HandleAsync(failure, token);
        var completedBeforePublication = handling.IsCompleted;
        publication.SetResult();
        await handling.WaitAsync(token);

        // Assert
        completedBeforePublication.Should().BeFalse();
        published.Should().Equal(
            new MatchLeaveRequestedEvent(failure.MatchId, failure.MatchVersion));
    }

    [Fact(DisplayName = "Cannot request that the replica leave without an engine failure event.")]
    [Trait("Category", "Unit")]
    public async Task CannotRequestReplicaLeaveWithoutEngineFailureEventAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var handler = new ReplicaMatchEngineFailedHandler(Mock.Of<IMatchDispatcher>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() => handler.HandleAsync(null!, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }
}
