using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

public sealed class MatchSessionManagerTests
{
    [Fact(DisplayName = "Accepts a session factory and a sessions cache.")]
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

    [Fact(DisplayName = "Keeps a new session unpublished during synchronization.")]
    [Trait("Category", "Unit")]
    public async Task WaitsForSynchronizationBeforePublishingAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var synchronization = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);

        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Returns(synchronization.Task);
        session.SetupGet(x => x.State)
            .Returns(state.Object);
        session.Setup(x => x.StartAsync(token))
            .Returns(Task.CompletedTask);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .ReturnsAsync(session.Object);

        var addedBeforeSynchronization = false;
        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));
        cache.Setup(x => x.AddAsync(session.Object, token))
            .Callback(() =>
                addedBeforeSynchronization |= !synchronization.Task.IsCompleted)
            .Returns(ValueTask.CompletedTask);

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var opening = manager.OpenAsync(matchId, token);
        var found = await manager.FindAsync(matchId, token);
        var completedBeforeSynchronization = opening.IsCompleted;

        synchronization.SetResult();
        await opening.WaitAsync(token);

        // Assert
        found.Should().BeNull();
        addedBeforeSynchronization.Should().BeFalse();
        completedBeforeSynchronization.Should().BeFalse();
    }

    [Fact(DisplayName = "Keeps a new session unpublished during start.")]
    [Trait("Category", "Unit")]
    public async Task WaitsForStartBeforePublishingAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var start = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);

        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Returns(Task.CompletedTask);
        session.SetupGet(x => x.State)
            .Returns(state.Object);
        session.Setup(x => x.StartAsync(token))
            .Returns(start.Task);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .ReturnsAsync(session.Object);

        var addedBeforeStart = false;
        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));
        cache.Setup(x => x.AddAsync(session.Object, token))
            .Callback(() => addedBeforeStart |= !start.Task.IsCompleted)
            .Returns(ValueTask.CompletedTask);

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var opening = manager.OpenAsync(matchId, token);
        var found = await manager.FindAsync(matchId, token);
        var completedBeforeStart = opening.IsCompleted;

        start.SetResult();
        await opening.WaitAsync(token);

        // Assert
        found.Should().BeNull();
        addedBeforeStart.Should().BeFalse();
        completedBeforeStart.Should().BeFalse();
    }

    [Fact(DisplayName = "Synchronizes, starts, and publishes a new session in order.")]
    [Trait("Category", "Unit")]
    public async Task OpensCreatedSessionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var calls = new List<string>();

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Callback(() => calls.Add(nameof(IReadOnlyMatchState.Status)))
            .Returns(MatchStatus.Created);

        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Callback(() => calls.Add(nameof(IMatchSession.SynchronizeAsync)))
            .Returns(Task.CompletedTask);
        session.SetupGet(x => x.State)
            .Returns(state.Object);
        session.Setup(x => x.StartAsync(token))
            .Callback(() => calls.Add(nameof(IMatchSession.StartAsync)))
            .Returns(Task.CompletedTask);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchSessionFactory.CreateAsync)))
            .ReturnsAsync(session.Object);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.SetupSequence(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null))
            .Returns(ValueTask.FromResult<IMatchSession?>(session.Object));
        cache.Setup(x => x.AddAsync(session.Object, token))
            .Callback(() => calls.Add(nameof(IMatchSessionsCache.AddAsync)))
            .Returns(ValueTask.CompletedTask);

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var opened = await manager.OpenAsync(matchId, token);
        var found = await manager.FindAsync(matchId, token);

        // Assert
        calls.Should().Equal(
            nameof(IMatchSessionFactory.CreateAsync),
            nameof(IMatchSession.SynchronizeAsync),
            nameof(IReadOnlyMatchState.Status),
            nameof(IMatchSession.StartAsync),
            nameof(IMatchSessionsCache.AddAsync));
        opened.Should().BeSameAs(session.Object);
        found.Should().BeSameAs(opened);
    }

    [Theory(DisplayName = "Publishes a restored session without starting it again.")]
    [InlineData(MatchStatus.Running)]
    [InlineData(MatchStatus.Finished)]
    [Trait("Category", "Unit")]
    public async Task OpensRestoredSessionAsync(MatchStatus restoredStatus)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var calls = new List<string>();

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Callback(() => calls.Add("Status"))
            .Returns(restoredStatus);

        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Callback(() => calls.Add(nameof(IMatchSession.SynchronizeAsync)))
            .Returns(Task.CompletedTask);
        session.SetupGet(x => x.State)
            .Returns(state.Object);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchSessionFactory.CreateAsync)))
            .ReturnsAsync(session.Object);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchSessionsCache.FindAsync)))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));
        cache.Setup(x => x.AddAsync(session.Object, token))
            .Callback(() => calls.Add(nameof(IMatchSessionsCache.AddAsync)))
            .Returns(ValueTask.CompletedTask);

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var opened = await manager.OpenAsync(matchId, token);

        // Assert
        opened.Should().BeSameAs(session.Object);
        calls.Should().Equal(
            nameof(IMatchSessionsCache.FindAsync),
            nameof(IMatchSessionFactory.CreateAsync),
            nameof(IMatchSession.SynchronizeAsync),
            "Status",
            nameof(IMatchSessionsCache.AddAsync));
    }

    [Fact(DisplayName = "Opens another match while the first is synchronizing.")]
    [Trait("Category", "Unit")]
    public async Task OpensIndependentMatchesAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var firstId = new MatchId(Guid.NewGuid());
        var secondId = new MatchId(Guid.NewGuid());
        var synchronized = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Running);

        var first = new Mock<IMatchSession>(MockBehavior.Strict);
        first.Setup(x => x.SynchronizeAsync(token))
            .Returns(synchronized.Task);
        first.SetupGet(x => x.State)
            .Returns(state.Object);

        var second = new Mock<IMatchSession>(MockBehavior.Strict);
        second.Setup(x => x.SynchronizeAsync(token))
            .Returns(Task.CompletedTask);
        second.SetupGet(x => x.State)
            .Returns(state.Object);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(firstId, token))
            .ReturnsAsync(first.Object);
        factory.Setup(x => x.CreateAsync(secondId, token))
            .ReturnsAsync(second.Object);

        var published = new List<IMatchSession>();
        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.SetupSequence(x => x.FindAsync(firstId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null))
            .Returns(ValueTask.FromResult<IMatchSession?>(first.Object));
        cache.SetupSequence(x => x.FindAsync(secondId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null))
            .Returns(ValueTask.FromResult<IMatchSession?>(second.Object));
        cache.Setup(x => x.AddAsync(first.Object, token))
            .Callback(() => published.Add(first.Object))
            .Returns(ValueTask.CompletedTask);
        cache.Setup(x => x.AddAsync(second.Object, token))
            .Callback(() => published.Add(second.Object))
            .Returns(ValueTask.CompletedTask);

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var openingFirst = manager.OpenAsync(firstId, token);
        var openedSecond = await manager.OpenAsync(secondId, token)
            .WaitAsync(TimeSpan.FromSeconds(5), token);
        var foundSecond = await manager.FindAsync(secondId, token);
        var firstWasPending = !openingFirst.IsCompleted;

        synchronized.SetResult();
        var openedFirst = await openingFirst.WaitAsync(token);
        var foundFirst = await manager.FindAsync(firstId, token);

        // Assert
        firstWasPending.Should().BeTrue();
        openedSecond.Should().BeSameAs(second.Object);
        foundSecond.Should().BeSameAs(openedSecond);
        openedFirst.Should().BeSameAs(first.Object);
        foundFirst.Should().BeSameAs(openedFirst);
        published.Should().Equal(second.Object, first.Object);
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
            .Returns(() => Task.FromCanceled<IMatchSession>(token));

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

    [Fact(DisplayName = "Propagates a failure during synchronization.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesFailureDuringSynchronizationAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var disposeCalls = 0;
        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Throws<IOException>();
        session.Setup(x => x.DisposeAsync())
            .Callback(() => disposeCalls++)
            .Returns(ValueTask.CompletedTask);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .ReturnsAsync(session.Object);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));

        // Assert
        exception.Should().BeOfType<IOException>();
        disposeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cleans up when synchronization is canceled.")]
    [Trait("Category", "Unit")]
    public async Task HandlesCancellationDuringSynchronizationAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;

        var matchId = new MatchId(Guid.NewGuid());

        var disposeCalls = 0;
        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Callback(() => cancellation.Cancel())
            .Returns(() => Task.FromCanceled(token));
        session.Setup(x => x.DisposeAsync())
            .Callback(() => disposeCalls++)
            .Returns(ValueTask.CompletedTask);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .ReturnsAsync(session.Object);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));

        // Assert
        exception.Should().BeOfType<TaskCanceledException>();
        disposeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Propagates a failure during startup.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesFailureDuringStartAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);

        var disposeCalls = 0;
        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Returns(Task.CompletedTask);
        session.SetupGet(x => x.State)
            .Returns(state.Object);
        session.Setup(x => x.StartAsync(token))
            .Throws<IOException>();
        session.Setup(x => x.DisposeAsync())
            .Callback(() => disposeCalls++)
            .Returns(ValueTask.CompletedTask);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .ReturnsAsync(session.Object);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));

        // Assert
        exception.Should().BeOfType<IOException>();
        disposeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cleans up when startup is canceled.")]
    [Trait("Category", "Unit")]
    public async Task HandlesCancellationDuringStartAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;

        var matchId = new MatchId(Guid.NewGuid());

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);

        var disposeCalls = 0;
        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Returns(Task.CompletedTask);
        session.SetupGet(x => x.State)
            .Returns(state.Object);
        session.Setup(x => x.StartAsync(token))
            .Callback(() => cancellation.Cancel())
            .Returns(() => Task.FromCanceled(token));
        session.Setup(x => x.DisposeAsync())
            .Callback(() => disposeCalls++)
            .Returns(ValueTask.CompletedTask);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(matchId, token))
            .ReturnsAsync(session.Object);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(matchId, token))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));

        var manager = new MatchSessionManager(factory.Object, cache.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            manager.OpenAsync(matchId, token));

        // Assert
        exception.Should().BeOfType<TaskCanceledException>();
        disposeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Propagates a failure during publication.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesFailureDuringInsertionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);

        var disposeCalls = 0;
        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Returns(Task.CompletedTask);
        session.SetupGet(x => x.State)
            .Returns(state.Object);
        session.Setup(x => x.StartAsync(token))
            .Returns(Task.CompletedTask);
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

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);

        var disposeCalls = 0;
        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Returns(Task.CompletedTask);
        session.SetupGet(x => x.State)
            .Returns(state.Object);
        session.Setup(x => x.StartAsync(token))
            .Returns(Task.CompletedTask);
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

    [Fact(DisplayName = "Reopens from recorded startup after publication fails.")]
    [Trait("Category", "Unit")]
    public async Task ReopensFromRecordedStartupAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var calls = new List<string>();

        var created = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        created.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);

        var running = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        running.SetupGet(x => x.Status)
            .Callback(() => calls.Add("Read restored status"))
            .Returns(MatchStatus.Running);

        var first = new Mock<IMatchSession>(MockBehavior.Strict);
        first.Setup(x => x.SynchronizeAsync(token))
            .Returns(Task.CompletedTask);
        first.SetupGet(x => x.State)
            .Returns(created.Object);
        first.Setup(x => x.StartAsync(token))
            .Callback(() => calls.Add("Record startup"))
            .Returns(Task.CompletedTask);
        first.Setup(x => x.DisposeAsync())
            .Callback(() => calls.Add("Dispose failed session"))
            .Returns(ValueTask.CompletedTask);

        var restored = new Mock<IMatchSession>(MockBehavior.Strict);
        restored.Setup(x => x.SynchronizeAsync(token))
            .Callback(() => calls.Add("Replay recorded startup"))
            .Returns(Task.CompletedTask);
        restored.SetupGet(x => x.State)
            .Returns(running.Object);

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
            "Record startup",
            "Fail publication",
            "Dispose failed session",
            "Replay recorded startup",
            "Read restored status",
            "Publish restored session");
    }

    [Fact(DisplayName = "Rejects an occupied match ID before creating a session.")]
    [Trait("Category", "Unit")]
    public async Task RejectsOccupiedMatchIdAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var existing = Mock.Of<IMatchSession>(MockBehavior.Strict);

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
        var existing = Mock.Of<IMatchSession>(MockBehavior.Strict);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Running);

        var disposeCalls = 0;
        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Returns(Task.CompletedTask);
        session.SetupGet(x => x.State)
            .Returns(state.Object);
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

        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.DisposeAsync())
            .Callback(() =>
            {
                calls.Add(nameof(IMatchSession.DisposeAsync));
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
            nameof(IMatchSession.DisposeAsync));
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

        var closed = new Mock<IMatchSession>(MockBehavior.Strict);
        closed.Setup(x => x.DisposeAsync())
            .Callback(() => calls.Add("Close prior session"))
            .Returns(ValueTask.CompletedTask);

        var first = new Mock<IMatchSession>(MockBehavior.Strict);
        first.Setup(x => x.DisposeAsync())
            .Callback(() => calls.Add("Dispose first remaining session"))
            .Returns(ValueTask.CompletedTask);

        var second = new Mock<IMatchSession>(MockBehavior.Strict);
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

        var first = new Mock<IMatchSession>(MockBehavior.Strict);
        first.Setup(x => x.DisposeAsync())
            .Callback(() => disposing.SetResult())
            .Returns(new ValueTask(disposeFirst.Task));

        var secondDisposeCalls = 0;
        var second = new Mock<IMatchSession>(MockBehavior.Strict);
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
