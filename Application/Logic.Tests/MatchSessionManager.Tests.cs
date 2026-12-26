using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

public sealed class MatchSessionManagerTests
{
    [Fact(DisplayName = "Accepts a session factory and cache.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            Mock.Of<IMatchSessionsCache>(MockBehavior.Strict));

        // Assert
        manager.Should().NotBeNull();
    }

    [Fact(DisplayName = "Requires a session factory.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutFactory()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSessionManager(
                null!,
                Mock.Of<IMatchSessionsCache>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a sessions cache.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutCache()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSessionManager(
                Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Opens another match while the first is being created.")]
    [Trait("Category", "Unit")]
    public async Task OpensIndependentMatchesAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var firstId = new MatchId(Guid.NewGuid());
        var secondId = new MatchId(Guid.NewGuid());
        var creation = new TaskCompletionSource<IOwnedMatchSession>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var first = Mock.Of<IOwnedMatchSession>(MockBehavior.Strict);
        var second = Mock.Of<IOwnedMatchSession>(MockBehavior.Strict);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(firstId, token))
            .Returns(creation.Task);
        factory.Setup(x => x.CreateAsync(secondId, token))
            .ReturnsAsync(second);

        var published = new List<IOwnedMatchSession>();
        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.SetupSequence(x => x.FindAsync(firstId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null))
            .Returns(ValueTask.FromResult<IMatchSession?>(null))
            .Returns(ValueTask.FromResult<IMatchSession?>(first));
        cache.SetupSequence(x => x.FindAsync(secondId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null))
            .Returns(ValueTask.FromResult<IMatchSession?>(second));
        cache.Setup(x => x.AddAsync(first, token))
            .Callback(() => published.Add(first))
            .Returns(ValueTask.CompletedTask);
        cache.Setup(x => x.AddAsync(second, token))
            .Callback(() => published.Add(second))
            .Returns(ValueTask.CompletedTask);

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var openingFirst = manager.OpenAsync(firstId, token);
        var foundWhileCreating = await manager.FindAsync(firstId, token);
        var openedSecond = await manager.OpenAsync(secondId, token)
            .WaitAsync(TimeSpan.FromSeconds(5), token);
        var foundSecond = await manager.FindAsync(secondId, token);
        var firstWasPending = !openingFirst.IsCompleted;

        creation.SetResult(first);
        var openedFirst = await openingFirst.WaitAsync(token);
        var foundFirst = await manager.FindAsync(firstId, token);

        // Assert
        foundWhileCreating.Should().BeNull();
        firstWasPending.Should().BeTrue();
        openedSecond.Should().BeSameAs(second);
        foundSecond.Should().BeSameAs(openedSecond);
        openedFirst.Should().BeSameAs(first);
        foundFirst.Should().BeSameAs(openedFirst);
        published.Should().Equal(second, first);
    }

    [Fact(DisplayName = "Opens a new session after closing the previous session.")]
    [Trait("Category", "Unit")]
    public async Task ReopensClosedSessionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var replacement = Mock.Of<IOwnedMatchSession>(MockBehavior.Strict);
        var calls = new List<string>();

        var previous = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        previous.Setup(x => x.DisposeAsync())
            .Callback(() => calls.Add(nameof(IOwnedMatchSession.DisposeAsync)))
            .Returns(ValueTask.CompletedTask);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchSessionFactory.CreateAsync)))
            .ReturnsAsync(replacement);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.RemoveAsync(matchId, token))
            .ReturnsAsync(previous.Object);
        cache.SetupSequence(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null))
            .Returns(ValueTask.FromResult<IMatchSession?>(null))
            .Returns(ValueTask.FromResult<IMatchSession?>(replacement));
        cache.Setup(x => x.AddAsync(replacement, token))
            .Callback(() => calls.Add(nameof(IMatchSessionsCache.AddAsync)))
            .Returns(ValueTask.CompletedTask);

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        await manager.CloseAsync(matchId, token);
        var foundAfterClose = await manager.FindAsync(matchId, token);
        var reopened = await manager.OpenAsync(matchId, token);
        var foundAfterReopening = await manager.FindAsync(matchId, token);

        // Assert
        foundAfterClose.Should().BeNull();
        reopened.Should().BeSameAs(replacement);
        foundAfterReopening.Should().BeSameAs(replacement);
        calls.Should().Equal(
            nameof(IOwnedMatchSession.DisposeAsync),
            nameof(IMatchSessionFactory.CreateAsync),
            nameof(IMatchSessionsCache.AddAsync));
    }

    [Fact(DisplayName = "Propagates a failure during creation.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesFailureDuringFactoryAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .Throws<IOException>();

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));

        // Assert
        exception.Should().BeOfType<IOException>();
    }

    [Fact(DisplayName = "Cleans up when creation is canceled.")]
    [Trait("Category", "Unit")]
    public async Task HandlesCancellationDuringFactoryAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;

        var matchId = new MatchId(Guid.NewGuid());

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .Callback(() => cancellation.Cancel())
            .Returns(() => Task.FromCanceled<IOwnedMatchSession>(token));

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));

        // Assert
        exception.Should().BeOfType<TaskCanceledException>();
    }

    [Fact(DisplayName = "Propagates a failure during publication.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesFailureDuringInsertionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var disposeCalls = 0;
        var session = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.DisposeAsync())
            .Callback(() => disposeCalls++)
            .Returns(ValueTask.CompletedTask);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .ReturnsAsync(session.Object);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));
        cache.Setup(x => x.AddAsync(session.Object, token))
            .Throws<IOException>();

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));

        // Assert
        exception.Should().BeOfType<IOException>();
        disposeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cleans up when publication is canceled.")]
    [Trait("Category", "Unit")]
    public async Task HandlesCancellationDuringInsertionAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;

        var matchId = new MatchId(Guid.NewGuid());

        var disposeCalls = 0;
        var session = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.DisposeAsync())
            .Callback(() => disposeCalls++)
            .Returns(ValueTask.CompletedTask);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .ReturnsAsync(session.Object);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));
        cache.Setup(x => x.AddAsync(session.Object, token))
            .Callback(() => cancellation.Cancel())
            .Returns(() => ValueTask.FromCanceled(token));

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));

        // Assert
        exception.Should().BeOfType<TaskCanceledException>();
        disposeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Reopens after publication fails.")]
    [Trait("Category", "Unit")]
    public async Task ReopensAfterPublicationFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var calls = new List<string>();

        var first = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        first.Setup(x => x.DisposeAsync())
            .Callback(() => calls.Add("Dispose failed session"))
            .Returns(ValueTask.CompletedTask);

        var restored = new Mock<IOwnedMatchSession>(MockBehavior.Strict);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.SetupSequence(x => x.CreateAsync(matchId, token))
            .ReturnsAsync(first.Object)
            .ReturnsAsync(restored.Object);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.SetupSequence(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null))
            .Returns(ValueTask.FromResult<IMatchSession?>(null))
            .Returns(ValueTask.FromResult<IMatchSession?>(null))
            .Returns(ValueTask.FromResult<IMatchSession?>(restored.Object));
        cache.Setup(x => x.AddAsync(first.Object, token))
            .Callback(() => calls.Add("Fail publication"))
            .Throws<IOException>();
        cache.Setup(x => x.AddAsync(restored.Object, token))
            .Callback(() => calls.Add("Publish restored session"))
            .Returns(ValueTask.CompletedTask);

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));
        var foundAfterFailure = await manager.FindAsync(matchId, token);
        var reopened = await manager.OpenAsync(matchId, token);
        var foundAfterRetry = await manager.FindAsync(matchId, token);

        // Assert
        exception.Should().BeOfType<IOException>();
        foundAfterFailure.Should().BeNull();
        reopened.Should().BeSameAs(restored.Object);
        foundAfterRetry.Should().BeSameAs(reopened);
        calls.Should().Equal(
            "Fail publication",
            "Dispose failed session",
            "Publish restored session");
    }

    [Fact(DisplayName = "Rejects an occupied match ID before creating a session.")]
    [Trait("Category", "Unit")]
    public async Task RejectsOccupiedMatchIdAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var existing = Mock.Of<IOwnedMatchSession>(MockBehavior.Strict);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(existing));

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));
        var found = await manager.FindAsync(matchId, token);

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        found.Should().BeSameAs(existing);
    }

    [Fact(DisplayName = "Disposes only the new session on an insertion conflict.")]
    [Trait("Category", "Unit")]
    public async Task CleansUpOnlyLosingSessionAfterConflictAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var existing = Mock.Of<IOwnedMatchSession>(MockBehavior.Strict);

        var disposeCalls = 0;
        var session = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.DisposeAsync())
            .Callback(() => disposeCalls++)
            .Returns(ValueTask.CompletedTask);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .ReturnsAsync(session.Object);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.SetupSequence(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null))
            .Returns(ValueTask.FromResult<IMatchSession?>(existing));
        cache.Setup(x => x.AddAsync(session.Object, token))
            .Throws<InvalidOperationException>();

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));
        var found = await manager.FindAsync(matchId, token);

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        disposeCalls.Should().Be(1);
        found.Should().BeSameAs(existing);
    }

    [Fact(DisplayName = "Rejects a canceled token before opening.")]
    [Trait("Category", "Unit")]
    public async Task OpenRejectsCancellationBeforeCacheAccessAsync()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            Mock.Of<IMatchSessionsCache>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(new(Guid.NewGuid()), token));

        // Assert
        exception.Should().BeOfType<OperationCanceledException>();
    }

    [Fact(DisplayName = "Removes a session before disposal and completes cleanup.")]
    [Trait("Category", "Unit")]
    public async Task CloseRemovesBeforeFinishingDisposalAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var closingToken = cancellation.Token;
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var disposing = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var disposed = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new List<string>();

        var session = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.DisposeAsync())
            .Callback(() =>
            {
                calls.Add(nameof(IOwnedMatchSession.DisposeAsync));
                disposing.SetResult();
            })
            .Returns(new ValueTask(disposed.Task));

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.RemoveAsync(matchId, closingToken))
            .Callback(() => calls.Add(nameof(IMatchSessionsCache.RemoveAsync)))
            .Returns(ValueTask.FromResult<IMatchSession?>(session.Object));
        cache.Setup(x => x.RemoveAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        var closing = manager.CloseAsync(matchId, closingToken);
        await Task.WhenAny(disposing.Task, closing).WaitAsync(token);
        cancellation.Cancel();
        var foundWhileClosing = await manager.FindAsync(matchId, token);
        var repeatedClose = await Record.ExceptionAsync(() =>
            manager.CloseAsync(matchId, token));
        var wasPending = !closing.IsCompleted;
        disposed.SetResult();
        await closing.WaitAsync(token);

        // Assert
        foundWhileClosing.Should().BeNull();
        repeatedClose.Should().BeOfType<InvalidOperationException>();
        wasPending.Should().BeTrue();
        calls.Should().Equal(
            nameof(IMatchSessionsCache.RemoveAsync),
            nameof(IOwnedMatchSession.DisposeAsync));
    }

    [Fact(DisplayName = "Rejects a canceled token before closing.")]
    [Trait("Category", "Unit")]
    public async Task CloseRejectsCancellationBeforeCacheAccessAsync()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            Mock.Of<IMatchSessionsCache>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.CloseAsync(new(Guid.NewGuid()), token));

        // Assert
        exception.Should().BeOfType<OperationCanceledException>();
    }

    [Fact(DisplayName = "Can keep the replacement session when a stale local failure requests closure.")]
    [Trait("Category", "Unit")]
    public async Task CanKeepReplacementSessionAfterStaleCloseAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var staleId = new MatchSessionId(Guid.NewGuid());
        var replacement = Mock.Of<IOwnedMatchSession>(MockBehavior.Strict);

        var conditionalRemovals = 0;
        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.RemoveAsync(matchId, staleId, token))
            .Callback(() => conditionalRemovals++)
            .ReturnsAsync((IMatchSession?)null);
        cache.Setup(x => x.FindAsync(matchId, token))
            .ReturnsAsync(replacement);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        var closed = await manager.TryCloseAsync(matchId, staleId, token);
        var current = await manager.FindAsync(matchId, token);

        // Assert
        closed.Should().BeFalse();
        current.Should().BeSameAs(replacement);
        conditionalRemovals.Should().Be(1);
    }

    [Fact(DisplayName = "Can dispose only once when an abort races with closing a failed session.")]
    [Trait("Category", "Unit")]
    public async Task CanDisposeOnceWhenAbortAndFailureClosuresOverlapAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var sessionId = new MatchSessionId(Guid.NewGuid());
        var disposal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var disposeCalls = 0;
        var session = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.DisposeAsync())
            .Callback(() => disposeCalls++)
            .Returns(new ValueTask(disposal.Task));

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.RemoveAsync(matchId, sessionId, token))
            .ReturnsAsync(session.Object);
        cache.Setup(x => x.RemoveAsync(matchId, token))
            .ReturnsAsync((IMatchSession?)null);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        var closingFailedSession = manager.TryCloseAsync(matchId, sessionId, token);
        var abortClosedSession = await manager.TryCloseAsync(matchId, null, token);
        var disposalWasPending = !closingFailedSession.IsCompleted;
        disposal.SetResult();
        var closedFailedSession = await closingFailedSession.WaitAsync(token);

        // Assert
        closedFailedSession.Should().BeTrue();
        abortClosedSession.Should().BeFalse();
        disposalWasPending.Should().BeTrue();
        disposeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Looking up an unopened match does not create a session.")]
    [Trait("Category", "Unit")]
    public async Task FindsNoSessionForUnopenedMatchAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        var found = await manager.FindAsync(matchId, token);

        // Assert
        found.Should().BeNull();
    }

    [Fact(DisplayName = "Rejects a canceled token before lookup.")]
    [Trait("Category", "Unit")]
    public async Task FindRejectsCancellationBeforeCacheAccessAsync()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            Mock.Of<IMatchSessionsCache>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.FindAsync(new(Guid.NewGuid()), token).AsTask());

        // Assert
        exception.Should().BeOfType<OperationCanceledException>();
    }

    [Fact(DisplayName = "Clears the cache and disposes the remaining sessions once.")]
    [Trait("Category", "Unit")]
    public async Task DisposeClearsAndDisposesRemainingSessionsOnceAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var closedId = new MatchId(Guid.NewGuid());
        var calls = new List<string>();

        var closed = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        closed.Setup(x => x.DisposeAsync())
            .Callback(() => calls.Add("Close prior session"))
            .Returns(ValueTask.CompletedTask);

        var first = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        first.Setup(x => x.DisposeAsync())
            .Callback(() => calls.Add("Dispose first remaining session"))
            .Returns(ValueTask.CompletedTask);

        var second = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        second.Setup(x => x.DisposeAsync())
            .Callback(() => calls.Add("Dispose second remaining session"))
            .Returns(ValueTask.CompletedTask);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.RemoveAsync(closedId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(closed.Object));
        cache.Setup(x => x.ClearAsync(CancellationToken.None))
            .Callback(() => calls.Add(nameof(IMatchSessionsCache.ClearAsync)))
            .ReturnsAsync([first.Object, second.Object]);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        await manager.CloseAsync(closedId, token);
        await manager.DisposeAsync();
        await manager.DisposeAsync();

        // Assert
        calls.Should().Equal(
            "Close prior session",
            nameof(IMatchSessionsCache.ClearAsync),
            "Dispose first remaining session",
            "Dispose second remaining session");
    }

    [Fact(DisplayName = "Waits for the first session before disposing the next one.")]
    [Trait("Category", "Unit")]
    public async Task DisposeWaitsForEachSessionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var disposing = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var disposeFirst = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var first = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        first.Setup(x => x.DisposeAsync())
            .Callback(() => disposing.SetResult())
            .Returns(new ValueTask(disposeFirst.Task));

        var secondDisposeCalls = 0;
        var second = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        second.Setup(x => x.DisposeAsync())
            .Callback(() => secondDisposeCalls++)
            .Returns(ValueTask.CompletedTask);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.ClearAsync(CancellationToken.None))
            .ReturnsAsync([first.Object, second.Object]);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        var disposal = manager.DisposeAsync().AsTask();
        await Task.WhenAny(disposing.Task, disposal).WaitAsync(token);
        var completedBeforeFirstFinished = disposal.IsCompleted;
        var secondCallsBeforeFirstFinished = secondDisposeCalls;

        disposeFirst.SetResult();
        await disposal.WaitAsync(token);

        // Assert
        completedBeforeFirstFinished.Should().BeFalse();
        secondCallsBeforeFirstFinished.Should().Be(0);
        secondDisposeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Rejects opening after manager disposal.")]
    [Trait("Category", "Unit")]
    public async Task OpenRejectsDisposedManagerAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.ClearAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult<IEnumerable<IMatchSession>>([]));

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);
        await manager.DisposeAsync();

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(new(Guid.NewGuid()), token));

        // Assert
        exception.Should().BeOfType<ObjectDisposedException>();
    }

    [Fact(DisplayName = "Rejects closing after manager disposal.")]
    [Trait("Category", "Unit")]
    public async Task CloseRejectsDisposedManagerAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.ClearAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult<IEnumerable<IMatchSession>>([]));

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);
        await manager.DisposeAsync();

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.CloseAsync(new(Guid.NewGuid()), token));

        // Assert
        exception.Should().BeOfType<ObjectDisposedException>();
    }

    [Fact(DisplayName = "Rejects lookup after manager disposal.")]
    [Trait("Category", "Unit")]
    public async Task FindRejectsDisposedManagerAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.ClearAsync(CancellationToken.None))
            .Returns(ValueTask.FromResult<IEnumerable<IMatchSession>>([]));

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);
        await manager.DisposeAsync();

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.FindAsync(new(Guid.NewGuid()), token).AsTask());

        // Assert
        exception.Should().BeOfType<ObjectDisposedException>();
    }
}
