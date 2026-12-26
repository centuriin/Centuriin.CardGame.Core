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

    [Fact(DisplayName = "Can return null for a missing session identifier.")]
    [Trait("Category", "Unit")]
    public async Task CanReturnNullForMissingSessionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var sessionId = new MatchSessionId(Guid.NewGuid());

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(sessionId, token))
            .ReturnsAsync((IMatchSession?)null);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        var found = await manager.FindAsync(sessionId, token);

        // Assert
        found.Should().BeNull();
    }

    [Fact(DisplayName = "Cannot look up a session with a canceled token.")]
    [Trait("Category", "Unit")]
    public async Task CannotFindSessionWithCanceledTokenAsync()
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
        exception.Should().NotBeNull()
            .And.BeOfType<OperationCanceledException>();
    }

    [Fact(DisplayName = "Cannot look up a session when the cache is disposed.")]
    [Trait("Category", "Unit")]
    public async Task CannotFindSessionWhenCacheIsDisposedAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var sessionId = new MatchSessionId(Guid.NewGuid());
        var failure = new ObjectDisposedException(nameof(IMatchSessionsCache));

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(sessionId, token))
            .Returns(ValueTask.FromException<IMatchSession?>(failure));

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() => manager.FindAsync(sessionId, token).AsTask());

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ObjectDisposedException>()
            .Which.Should().BeSameAs(failure);
    }

    [Fact(DisplayName = "Can open another match while the first is being created.")]
    [Trait("Category", "Unit")]
    public async Task CanOpenIndependentMatchesAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var firstId = new MatchId(Guid.NewGuid());
        var secondId = new MatchId(Guid.NewGuid());
        var firstSessionId = new MatchSessionId(Guid.NewGuid());
        var secondSessionId = new MatchSessionId(Guid.NewGuid());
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
        cache.Setup(x => x.FindMatchRelatedAsync(firstId, token))
            .ReturnsAsync((IMatchSession?)null);
        cache.Setup(x => x.FindMatchRelatedAsync(secondId, token))
            .ReturnsAsync((IMatchSession?)null);
        cache.SetupSequence(x => x.FindAsync(firstSessionId, token))
            .ReturnsAsync((IMatchSession?)null)
            .ReturnsAsync(first);
        cache.Setup(x => x.FindAsync(secondSessionId, token))
            .ReturnsAsync(second);
        cache.Setup(x => x.AddAsync(first, token))
            .Callback(() => published.Add(first))
            .Returns(ValueTask.CompletedTask);
        cache.Setup(x => x.AddAsync(second, token))
            .Callback(() => published.Add(second))
            .Returns(ValueTask.CompletedTask);

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var openingFirst = manager.OpenAsync(firstId, token);
        var foundWhileCreating = await manager.FindAsync(firstSessionId, token);
        var openedSecond = await manager.OpenAsync(secondId, token)
            .WaitAsync(TimeSpan.FromSeconds(5), token);
        var foundSecond = await manager.FindAsync(secondSessionId, token);
        var firstWasPending = !openingFirst.IsCompleted;

        creation.SetResult(first);
        var openedFirst = await openingFirst.WaitAsync(token);
        var foundFirst = await manager.FindAsync(firstSessionId, token);

        // Assert
        foundWhileCreating.Should().BeNull();
        firstWasPending.Should().BeTrue();
        openedSecond.Should().BeSameAs(second);
        foundSecond.Should().BeSameAs(openedSecond);
        openedFirst.Should().BeSameAs(first);
        foundFirst.Should().BeSameAs(openedFirst);
        published.Should().Equal(second, first);
    }

    [Fact(DisplayName = "Can open a new session after closing the previous session.")]
    [Trait("Category", "Unit")]
    public async Task CanReopenClosedSessionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var previousId = new MatchSessionId(Guid.NewGuid());
        var replacementId = new MatchSessionId(Guid.NewGuid());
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
        cache.Setup(x => x.RemoveAsync(previousId, token))
            .ReturnsAsync(previous.Object);
        cache.Setup(x => x.FindMatchRelatedAsync(matchId, token))
            .ReturnsAsync((IMatchSession?)null);
        cache.Setup(x => x.FindAsync(previousId, token))
            .ReturnsAsync((IMatchSession?)null);
        cache.Setup(x => x.FindAsync(replacementId, token))
            .ReturnsAsync(replacement);
        cache.Setup(x => x.AddAsync(replacement, token))
            .Callback(() => calls.Add(nameof(IMatchSessionsCache.AddAsync)))
            .Returns(ValueTask.CompletedTask);

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        await manager.CloseAsync(previousId, token);
        var foundAfterClose = await manager.FindAsync(previousId, token);
        var reopened = await manager.OpenAsync(matchId, token);
        var foundAfterReopening = await manager.FindAsync(replacementId, token);

        // Assert
        foundAfterClose.Should().BeNull();
        reopened.Should().BeSameAs(replacement);
        foundAfterReopening.Should().BeSameAs(replacement);
        calls.Should().Equal(
            nameof(IOwnedMatchSession.DisposeAsync),
            nameof(IMatchSessionFactory.CreateAsync),
            nameof(IMatchSessionsCache.AddAsync));
    }

    [Fact(DisplayName = "Can open a new session after cache insertion fails.")]
    [Trait("Category", "Unit")]
    public async Task CanReopenAfterInsertionFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var firstId = new MatchSessionId(Guid.NewGuid());
        var restoredId = new MatchSessionId(Guid.NewGuid());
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
        cache.Setup(x => x.FindMatchRelatedAsync(matchId, token))
            .ReturnsAsync((IMatchSession?)null);
        cache.Setup(x => x.FindAsync(firstId, token))
            .ReturnsAsync((IMatchSession?)null);
        cache.Setup(x => x.FindAsync(restoredId, token))
            .ReturnsAsync(restored.Object);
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
        var foundAfterFailure = await manager.FindAsync(firstId, token);
        var reopened = await manager.OpenAsync(matchId, token);
        var foundAfterRetry = await manager.FindAsync(restoredId, token);

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<IOException>();
        foundAfterFailure.Should().BeNull();
        reopened.Should().BeSameAs(restored.Object);
        foundAfterRetry.Should().BeSameAs(reopened);
        calls.Should().Equal(
            "Fail publication",
            "Dispose failed session",
            "Publish restored session");
    }

    [Fact(DisplayName = "Cannot open a session when creation fails.")]
    [Trait("Category", "Unit")]
    public async Task CannotOpenWhenCreationFailsAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .Throws<IOException>();

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindMatchRelatedAsync(matchId, token))
            .ReturnsAsync((IMatchSession?)null);

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<IOException>();
    }

    [Fact(DisplayName = "Cannot open a session when creation is canceled.")]
    [Trait("Category", "Unit")]
    public async Task CannotOpenWhenCreationIsCanceledAsync()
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
        cache.Setup(x => x.FindMatchRelatedAsync(matchId, token))
            .ReturnsAsync((IMatchSession?)null);

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<TaskCanceledException>();
    }

    [Fact(DisplayName = "Cannot open a session when cache insertion fails.")]
    [Trait("Category", "Unit")]
    public async Task CannotOpenWhenInsertionFailsAsync()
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
        cache.Setup(x => x.FindMatchRelatedAsync(matchId, token))
            .ReturnsAsync((IMatchSession?)null);
        cache.Setup(x => x.AddAsync(session.Object, token))
            .Throws<IOException>();

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<IOException>();
        disposeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot open a session when cache insertion is canceled.")]
    [Trait("Category", "Unit")]
    public async Task CannotOpenWhenInsertionIsCanceledAsync()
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
        cache.Setup(x => x.FindMatchRelatedAsync(matchId, token))
            .ReturnsAsync((IMatchSession?)null);
        cache.Setup(x => x.AddAsync(session.Object, token))
            .Callback(() => cancellation.Cancel())
            .Returns(() => ValueTask.FromCanceled(token));

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<TaskCanceledException>();
        disposeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot open a second session for an occupied match.")]
    [Trait("Category", "Unit")]
    public async Task CannotOpenAnOccupiedMatchAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var sessionId = new MatchSessionId(Guid.NewGuid());
        var existing = Mock.Of<IOwnedMatchSession>(MockBehavior.Strict);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindMatchRelatedAsync(matchId, token))
            .ReturnsAsync(existing);
        cache.Setup(x => x.FindAsync(sessionId, token))
            .ReturnsAsync(existing);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));
        var found = await manager.FindAsync(sessionId, token);

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<InvalidOperationException>();
        found.Should().BeSameAs(existing);
    }

    [Fact(DisplayName = "Can dispose only the new session on an insertion conflict.")]
    [Trait("Category", "Unit")]
    public async Task CanDisposeOnlyTheNewSessionAfterConflictAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var existingId = new MatchSessionId(Guid.NewGuid());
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
        cache.Setup(x => x.FindMatchRelatedAsync(matchId, token))
            .ReturnsAsync((IMatchSession?)null);
        cache.Setup(x => x.FindAsync(existingId, token))
            .ReturnsAsync(existing);
        cache.Setup(x => x.AddAsync(session.Object, token))
            .Throws<InvalidOperationException>();

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));
        var found = await manager.FindAsync(existingId, token);

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<InvalidOperationException>();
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

    [Fact(DisplayName = "Can remove a session by its identifier before disposal completes.")]
    [Trait("Category", "Unit")]
    public async Task CanRemoveBySessionIdBeforeDisposalCompletesAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;
        var subsequentToken = TestContext.Current.CancellationToken;

        var sessionId = new MatchSessionId(Guid.NewGuid());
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
        cache.Setup(x => x.RemoveAsync(sessionId, token))
            .Callback(() => calls.Add(nameof(IMatchSessionsCache.RemoveAsync)))
            .Returns(ValueTask.FromResult<IMatchSession?>(session.Object));
        cache.Setup(x => x.RemoveAsync(sessionId, subsequentToken))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));
        cache.Setup(x => x.FindAsync(sessionId, subsequentToken))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        var closing = manager.CloseAsync(sessionId, token);
        await Task.WhenAny(disposing.Task, closing).WaitAsync(subsequentToken);
        cancellation.Cancel();
        var foundWhileClosing = await manager.FindAsync(sessionId, subsequentToken);
        var repeatedClose = await Record.ExceptionAsync(() =>
            manager.CloseAsync(sessionId, subsequentToken));
        var wasPending = !closing.IsCompleted;
        disposed.SetResult();
        await closing.WaitAsync(subsequentToken);

        // Assert
        foundWhileClosing.Should().BeNull();
        repeatedClose.Should().BeNull();
        wasPending.Should().BeTrue();
        calls.Should().Equal(
            nameof(IMatchSessionsCache.RemoveAsync),
            nameof(IOwnedMatchSession.DisposeAsync));
    }

    [Fact(DisplayName = "Can keep the replacement session when a stale local failure requests closure.")]
    [Trait("Category", "Unit")]
    public async Task CanKeepReplacementSessionAfterStaleCloseAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var staleId = new MatchSessionId(Guid.NewGuid());
        var replacementId = new MatchSessionId(Guid.NewGuid());
        var replacement = Mock.Of<IOwnedMatchSession>(MockBehavior.Strict);

        var removeCalls = 0;
        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.RemoveAsync(staleId, token))
            .Callback(() => removeCalls++)
            .ReturnsAsync((IMatchSession?)null);
        cache.Setup(x => x.FindAsync(replacementId, token))
            .ReturnsAsync(replacement);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        await manager.CloseAsync(staleId, token);
        var current = await manager.FindAsync(replacementId, token);

        // Assert
        current.Should().BeSameAs(replacement);
        removeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot close a session with a canceled token.")]
    [Trait("Category", "Unit")]
    public async Task CannotCloseWithCanceledTokenAsync()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            Mock.Of<IMatchSessionsCache>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.CloseAsync(new MatchSessionId(Guid.NewGuid()), token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<OperationCanceledException>();
    }

    [Fact(DisplayName = "Can dispose once when another close follows removal by match identifier.")]
    [Trait("Category", "Unit")]
    public async Task CanDisposeOnceWhenClosingAfterRemovalByMatchIdAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var sessionId = new MatchSessionId(Guid.NewGuid());
        var disposal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var disposeCalls = 0;
        var session = new Mock<IOwnedMatchSession>(MockBehavior.Strict);
        session.SetupGet(x => x.Id)
            .Returns(sessionId);
        session.Setup(x => x.DisposeAsync())
            .Callback(() => disposeCalls++)
            .Returns(new ValueTask(disposal.Task));

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.SetupSequence(x => x.FindMatchRelatedAsync(matchId, token))
            .ReturnsAsync(session.Object)
            .ReturnsAsync((IMatchSession?)null);
        cache.SetupSequence(x => x.RemoveAsync(sessionId, token))
            .ReturnsAsync(session.Object)
            .ReturnsAsync((IMatchSession?)null);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            cache.Object);

        // Act
        var closingByMatch = manager.CloseAsync(matchId, token);
        await manager.CloseAsync(sessionId, token).WaitAsync(TimeSpan.FromSeconds(5), token);
        await manager.CloseAsync(matchId, token).WaitAsync(TimeSpan.FromSeconds(5), token);
        var disposalWasPending = !closingByMatch.IsCompleted;
        var matchLookups = cache.Invocations.Count(x =>
            x.Method.Name == nameof(IMatchSessionsCache.FindMatchRelatedAsync));
        var removals = cache.Invocations.Count(x =>
            x.Method.Name == nameof(IMatchSessionsCache.RemoveAsync));

        disposal.SetResult();
        await closingByMatch.WaitAsync(token);

        // Assert
        disposalWasPending.Should().BeTrue();
        matchLookups.Should().Be(2);
        removals.Should().Be(2);
        disposeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot close by match identifier with a canceled token.")]
    [Trait("Category", "Unit")]
    public async Task CannotCloseByMatchIdWithCanceledTokenAsync()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);

        var manager = new MatchSessionManager(
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict),
            Mock.Of<IMatchSessionsCache>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.CloseAsync(new MatchId(Guid.NewGuid()), token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<OperationCanceledException>();
    }
}
