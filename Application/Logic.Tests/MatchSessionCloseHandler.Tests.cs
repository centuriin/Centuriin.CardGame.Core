using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

using ICloseLogger = ICoreLogger<MatchSessionCloseHandler>;

public sealed class MatchSessionCloseHandlerTests
{
    [Fact(DisplayName = "Can be created with a session manager and a logger.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var handler = new MatchSessionCloseHandler(
            Mock.Of<IMatchSessionManager>(MockBehavior.Strict),
            Mock.Of<ICloseLogger>());

        // Assert
        handler.Should().NotBeNull();
    }

    [Fact(DisplayName = "Cannot be created without a session manager.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutSessionManager()
    {
        // Act
        var exception = Record.Exception(() => new MatchSessionCloseHandler(null!, Mock.Of<ICloseLogger>()));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a logger.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutLogger()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSessionCloseHandler(
                Mock.Of<IMatchSessionManager>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Theory(DisplayName = "Can close by the failed engine session's identity when it is still current.")]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Category", "Unit")]
    public async Task CanTryToCloseFailedEngineSessionAsync(bool closed)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var failure = new MatchEngineFailedEvent(
            new(Guid.NewGuid()),
            new(7),
            new(Guid.NewGuid()),
            new EngineException("The session engine failed."));

        var closeCalls = 0;
        var manager = new Mock<IMatchSessionManager>(MockBehavior.Strict);
        manager.Setup(x => x.TryCloseAsync(failure.MatchId, failure.SessionId, token))
            .Callback(() => closeCalls++)
            .ReturnsAsync(closed);

        var handler = new MatchSessionCloseHandler(manager.Object, Mock.Of<ICloseLogger>());

        // Act
        await handler.HandleAsync(failure, token);

        // Assert
        closeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot close a session without an engine failure event.")]
    [Trait("Category", "Unit")]
    public async Task CannotHandleWithoutEngineFailedEventAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var handler = new MatchSessionCloseHandler(
            Mock.Of<IMatchSessionManager>(MockBehavior.Strict),
            Mock.Of<ICloseLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() =>
            handler.HandleAsync((MatchEngineFailedEvent)null!, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can await closing the session whose batch publication failed.")]
    [Trait("Category", "Unit")]
    public async Task CanAwaitClosingSessionAfterPublicationFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var failure = new MatchEventsPublicationFailedEvent(
            new(Guid.NewGuid()),
            new(7),
            new(Guid.NewGuid()),
            new IOException("A batch subscriber failed."));
        var close = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var closeCalls = 0;
        var manager = new Mock<IMatchSessionManager>(MockBehavior.Strict);
        manager.Setup(x => x.TryCloseAsync(failure.MatchId, failure.SessionId, token))
            .Callback(() => closeCalls++)
            .Returns(close.Task);

        var handler = new MatchSessionCloseHandler(manager.Object, Mock.Of<ICloseLogger>());

        // Act
        var handling = handler.HandleAsync(failure, token);
        var completedBeforeClose = handling.IsCompleted;
        close.SetResult(true);
        await handling.WaitAsync(token);

        // Assert
        completedBeforeClose.Should().BeFalse();
        closeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot close a session without a batch publication failure event.")]
    [Trait("Category", "Unit")]
    public async Task CannotHandleWithoutEventsPublicationFailedEventAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var handler = new MatchSessionCloseHandler(
            Mock.Of<IMatchSessionManager>(MockBehavior.Strict),
            Mock.Of<ICloseLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() =>
            handler.HandleAsync((MatchEventsPublicationFailedEvent)null!, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can handle repeated confirmed aborts after the current session is gone.")]
    [Trait("Category", "Unit")]
    public async Task CanHandleRepeatedConfirmedAbortsAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var aborted = new MatchAbortedEvent(new(Guid.NewGuid()), new(7));

        var manager = new Mock<IMatchSessionManager>(MockBehavior.Strict);
        manager.SetupSequence(x => x.TryCloseAsync(aborted.MatchId, null, token))
            .ReturnsAsync(true)
            .ReturnsAsync(false);

        var handler = new MatchSessionCloseHandler(manager.Object, Mock.Of<ICloseLogger>());

        // Act
        await handler.HandleAsync(aborted, token);
        await handler.HandleAsync(aborted, token);
        var closeCalls = manager.Invocations.Count;

        // Assert
        closeCalls.Should().Be(2);
    }

    [Fact(DisplayName = "Cannot close a session without a confirmed abort event.")]
    [Trait("Category", "Unit")]
    public async Task CannotHandleWithoutAbortedEventAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var handler = new MatchSessionCloseHandler(
            Mock.Of<IMatchSessionManager>(MockBehavior.Strict),
            Mock.Of<ICloseLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() =>
            handler.HandleAsync((MatchAbortedEvent)null!, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }
}
