using System.Diagnostics;

using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.Engine;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Engine.Models.Profiles;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

using ILoadingAccessor = IMatchContextAccessor<MatchLoadingContextRequest, MatchLoadingContext>;
using IMatchDispatcher = IApplicationDispatcher<IMatchApplicationEvent>;
using IRestorationAccessor =
    IMatchContextAccessor<MatchRestorationContextRequest, MatchRestorationContext>;
using ISessionLogger = ICoreLogger<MatchSession>;

public sealed class MatchSessionFactoryTests
{
    [Fact(DisplayName = "Can be created with session dependencies.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var factory = new MatchSessionFactory<ReplicaMatch>(
            Mock.Of<IMatchFactory>(MockBehavior.Strict),
            [],
            Mock.Of<ILoadingAccessor>(MockBehavior.Strict),
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>());

        // Assert
        factory.Should().NotBeNull();
    }

    [Fact(DisplayName = "Cannot be created without a match factory.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutGameFactory()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSessionFactory<ReplicaMatch>(
                null!,
                [],
                Mock.Of<ILoadingAccessor>(MockBehavior.Strict),
                Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
                Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
                Mock.Of<ISessionLogger>()));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without loaders.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutLoaders()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSessionFactory<ReplicaMatch>(
                Mock.Of<IMatchFactory>(MockBehavior.Strict),
                null!,
                Mock.Of<ILoadingAccessor>(MockBehavior.Strict),
                Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
                Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
                Mock.Of<ISessionLogger>()));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a loading context accessor.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutLoadingContextAccessor()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSessionFactory<ReplicaMatch>(
                Mock.Of<IMatchFactory>(MockBehavior.Strict),
                [],
                null!,
                Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
                Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
                Mock.Of<ISessionLogger>()));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>()
            .Which.ParamName.Should().Be("loadingContextAccessor");
    }

    [Fact(DisplayName = "Cannot be created without a restoration context accessor.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutRestorationContextAccessor()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSessionFactory<ReplicaMatch>(
                Mock.Of<IMatchFactory>(MockBehavior.Strict),
                [],
                Mock.Of<ILoadingAccessor>(MockBehavior.Strict),
                null!,
                Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
                Mock.Of<ISessionLogger>()));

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
            new MatchSessionFactory<ReplicaMatch>(
                Mock.Of<IMatchFactory>(MockBehavior.Strict),
                [],
                Mock.Of<ILoadingAccessor>(MockBehavior.Strict),
                Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
                null!,
                Mock.Of<ISessionLogger>()));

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
            new MatchSessionFactory<ReplicaMatch>(
                Mock.Of<IMatchFactory>(MockBehavior.Strict),
                [],
                Mock.Of<ILoadingAccessor>(MockBehavior.Strict),
                Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
                Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Theory(DisplayName = "Can run loaders in order and await recorded history before returning.")]
    [InlineData(MatchStatus.Created, 0, 1)]
    [InlineData(MatchStatus.Running, 3, 4)]
    [Trait("Category", "Unit")]
    public async Task CanRunLoadersBeforeRestoringHistoryAsync(
        MatchStatus snapshotStatus,
        int snapshotVersion,
        int recordedVersion)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var loadedVersion = new MatchVersion(snapshotVersion);
        var restoredVersion = new MatchVersion(recordedVersion);
        var loadingContext = new MatchLoadingContext(
            Mock.Of<IGameProfile>(MockBehavior.Strict),
            new MatchSnapshot(matchId, snapshotStatus, loadedVersion, new(3), new([], []), []));
        var history = new TaskCompletionSource<MatchRestorationContext>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var batches = new BatchesCollection([new TestBatch(restoredVersion)]);
        var calls = new List<string>();

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupSequence(x => x.Version)
            .Returns(loadedVersion)
            .Returns(restoredVersion);
        match.Setup(x => x.Apply(batches))
            .Callback(() => calls.Add(nameof(IMatch.Apply)));

        var loading = new Mock<ILoadingAccessor>(MockBehavior.Strict);
        loading.Setup(x => x.GetContextAsync(
                It.Is<MatchLoadingContextRequest>(request => request.MatchId == matchId),
                token))
            .Callback(() => calls.Add("load context"))
            .ReturnsAsync(loadingContext);

        var firstLoader = new Mock<IMatchLoader>(MockBehavior.Strict);
        firstLoader.Setup(x => x.Load(match.Object, loadingContext))
            .Callback(() => calls.Add("first loader"));

        var secondLoader = new Mock<IMatchLoader>(MockBehavior.Strict);
        secondLoader.Setup(x => x.Load(match.Object, loadingContext))
            .Callback(() => calls.Add("second loader"));

        var matchFactory = new Mock<IMatchFactory>(MockBehavior.Strict);
        matchFactory.Setup(x => x.Create<ReplicaMatch>(matchId))
            .Returns(match.Object);

        var accessor = new Mock<IRestorationAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchRestorationContextRequest>(request =>
                    request.MatchId == matchId
                    && request.AfterVersion == loadedVersion),
                token))
            .Callback(() => calls.Add(nameof(IRestorationAccessor.GetContextAsync)))
            .Returns(history.Task);

        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                new MatchRestoredEvent(matchId, restoredVersion),
                token))
            .Callback(() => calls.Add(nameof(IMatchDispatcher.PublishAsync)))
            .Returns(Task.CompletedTask);

        var factory = new MatchSessionFactory<ReplicaMatch>(
            matchFactory.Object,
            [firstLoader.Object, secondLoader.Object],
            loading.Object,
            accessor.Object,
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var creation = factory.CreateAsync(matchId, token);
        var waitingForHistory = !creation.IsCompleted;
        history.SetResult(new MatchRestorationContext(matchId, batches));
        await using var session = await creation.WaitAsync(token);

        // Assert
        waitingForHistory.Should().BeTrue();
        session.Id.Value.Should().NotBeEmpty();
        session.MatchId.Should().Be(matchId);
        calls.Should().Equal(
            "load context",
            "first loader",
            "second loader",
            nameof(IRestorationAccessor.GetContextAsync),
            nameof(IMatch.Apply),
            nameof(IMatchDispatcher.PublishAsync));
    }

    [Theory(DisplayName = "Can create a session at the snapshot version when no later packages were recorded.")]
    [InlineData(MatchStatus.Created, 0)]
    [InlineData(MatchStatus.Running, 3)]
    [InlineData(MatchStatus.Finished, 7)]
    [Trait("Category", "Unit")]
    public async Task CanCreateSessionWithEmptyHistoryAsync(MatchStatus status, int versionValue)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var version = new MatchVersion(versionValue);
        var loadingContext = new MatchLoadingContext(
            Mock.Of<IGameProfile>(MockBehavior.Strict),
            new MatchSnapshot(matchId, status, version, new(3), new([], []), []));
        var calls = new List<string>();

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(status);

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Returns(version);
        match.SetupGet(x => x.State)
            .Returns(state.Object);

        var matchFactory = new Mock<IMatchFactory>(MockBehavior.Strict);
        matchFactory.Setup(x => x.Create<MasterMatch>(matchId))
            .Returns(match.Object);

        var loading = new Mock<ILoadingAccessor>(MockBehavior.Strict);
        loading.Setup(x => x.GetContextAsync(
                It.Is<MatchLoadingContextRequest>(request => request.MatchId == matchId),
                token))
            .Callback(() => calls.Add("load context"))
            .ReturnsAsync(loadingContext);

        var loader = new Mock<IMatchLoader>(MockBehavior.Strict);
        loader.Setup(x => x.Load(match.Object, loadingContext))
            .Callback(() => calls.Add("load snapshot"));

        var restoration = new Mock<IRestorationAccessor>(MockBehavior.Strict);
        restoration.Setup(x => x.GetContextAsync(
                It.Is<MatchRestorationContextRequest>(request =>
                    request.MatchId == matchId && request.AfterVersion == version),
                token))
            .Callback(() => calls.Add("read history"))
            .ReturnsAsync(new MatchRestorationContext(matchId, new BatchesCollection([])));

        var factory = new MatchSessionFactory<MasterMatch>(
            matchFactory.Object,
            [loader.Object],
            loading.Object,
            restoration.Object,
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>());

        // Act
        await using var session = await factory.CreateAsync(matchId, token);
        var actualVersion = session.Version;
        var actualStatus = session.State.Status;

        // Assert
        actualVersion.Should().Be(version);
        actualStatus.Should().Be(status);
        calls.Should().Equal("load context", "load snapshot", "read history");
    }

    [Fact(DisplayName = "Can request a fresh context and reuse the stored snapshot after a failed load.")]
    [Trait("Category", "Unit")]
    public async Task CanCreateSessionAfterFailedLoadAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var snapshot = new MatchSnapshot(matchId, MatchStatus.Created, MatchVersion.Default, new(3), new([], []), []);
        var firstContext = new MatchLoadingContext(Mock.Of<IGameProfile>(MockBehavior.Strict), snapshot);
        var secondContext = new MatchLoadingContext(Mock.Of<IGameProfile>(MockBehavior.Strict), snapshot);
        var failure = new IOException("Loading failed.");
        var calls = new List<string>();

        var firstMatch = new Mock<IMatch>(MockBehavior.Strict);
        firstMatch.SetupGet(x => x.Id)
            .Returns(matchId);

        var secondMatch = new Mock<IMatch>(MockBehavior.Strict);
        secondMatch.SetupGet(x => x.Id)
            .Returns(matchId);
        secondMatch.SetupGet(x => x.Version)
            .Returns(snapshot.Version);

        var matchFactory = new Mock<IMatchFactory>(MockBehavior.Strict);
        matchFactory.SetupSequence(x => x.Create<MasterMatch>(matchId))
            .Returns(firstMatch.Object)
            .Returns(secondMatch.Object);

        var loading = new Mock<ILoadingAccessor>(MockBehavior.Strict);
        loading.SetupSequence(x => x.GetContextAsync(
                It.Is<MatchLoadingContextRequest>(request => request.MatchId == matchId),
                token))
            .ReturnsAsync(firstContext)
            .ReturnsAsync(secondContext);

        var loader = new Mock<IMatchLoader>(MockBehavior.Strict);
        loader.Setup(x => x.Load(firstMatch.Object, firstContext))
            .Callback(() => calls.Add("first load"))
            .Throws(failure);
        loader.Setup(x => x.Load(secondMatch.Object, secondContext))
            .Callback(() => calls.Add("second load"));

        var restoration = new Mock<IRestorationAccessor>(MockBehavior.Strict);
        restoration.Setup(x => x.GetContextAsync(
                It.Is<MatchRestorationContextRequest>(request =>
                    request.MatchId == matchId && request.AfterVersion == snapshot.Version),
                token))
            .Callback(() => calls.Add("read history"))
            .ReturnsAsync(new MatchRestorationContext(matchId, new BatchesCollection([])));

        var factory = new MatchSessionFactory<MasterMatch>(
            matchFactory.Object,
            [loader.Object],
            loading.Object,
            restoration.Object,
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() => factory.CreateAsync(matchId, token));
        await using var session = await factory.CreateAsync(matchId, token);
        var requests = loading.Invocations.Count;

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<IOException>()
            .Which.Should().BeSameAs(failure);
        requests.Should().Be(2);
        calls.Should().Equal("first load", "second load", "read history");
    }

    [Fact(DisplayName = "Cannot load a match when its context source fails.")]
    [Trait("Category", "Unit")]
    public async Task CannotLoadWhenContextSourceFailsAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var failure = new IOException("Reading the loading context failed.");
        var reads = 0;

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);

        var matchFactory = new Mock<IMatchFactory>(MockBehavior.Strict);
        matchFactory.Setup(x => x.Create<MasterMatch>(matchId))
            .Returns(match.Object);

        var loading = new Mock<ILoadingAccessor>(MockBehavior.Strict);
        loading.Setup(x => x.GetContextAsync(
                It.Is<MatchLoadingContextRequest>(request => request.MatchId == matchId),
                token))
            .Callback(() => reads++)
            .Returns(Task.FromException<MatchLoadingContext>(failure));

        var factory = new MatchSessionFactory<MasterMatch>(
            matchFactory.Object,
            [Mock.Of<IMatchLoader>(MockBehavior.Strict)],
            loading.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() => factory.CreateAsync(matchId, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<IOException>()
            .Which.Should().BeSameAs(failure);
        reads.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot return a session when a loader fails with an engine error.")]
    [Trait("Category", "Unit")]
    public async Task CannotReturnSessionAfterLoaderFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var loadingContext = new MatchLoadingContext(
            Mock.Of<IGameProfile>(MockBehavior.Strict),
            new MatchSnapshot(matchId, MatchStatus.Created, MatchVersion.Default, new(3), new([], []), []));
        var failure = new EngineException("Loading failed.");

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);

        var matchFactory = new Mock<IMatchFactory>(MockBehavior.Strict);
        matchFactory.Setup(x => x.Create<MasterMatch>(matchId))
            .Returns(match.Object);

        var loading = new Mock<ILoadingAccessor>(MockBehavior.Strict);
        loading.Setup(x => x.GetContextAsync(
                It.Is<MatchLoadingContextRequest>(request => request.MatchId == matchId),
                token))
            .ReturnsAsync(loadingContext);

        var loader = new Mock<IMatchLoader>(MockBehavior.Strict);
        loader.Setup(x => x.Load(match.Object, loadingContext))
            .Throws(failure);

        var factory = new MatchSessionFactory<MasterMatch>(
            matchFactory.Object,
            [loader.Object, Mock.Of<IMatchLoader>(MockBehavior.Strict)],
            loading.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() =>
            factory.CreateAsync(matchId, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<EngineException>()
            .Which.Should().BeSameAs(failure);
    }

    [Fact(DisplayName = "Cannot return a session after replay fails and can release it before returning.")]
    [Trait("Category", "Unit")]
    public async Task CannotReturnSessionAfterFailedReplayAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var loadingContext = new MatchLoadingContext(
            Mock.Of<IGameProfile>(MockBehavior.Strict),
            new MatchSnapshot(matchId, MatchStatus.Created, MatchVersion.Default, new(3), new([], []), []));
        var batches = new BatchesCollection([new TestBatch(new(1))]);
        var failure = new EngineException("Applying the history failed.");

        using var parent = new Activity(nameof(CannotReturnSessionAfterFailedReplayAsync))
            .SetIdFormat(ActivityIdFormat.W3C)
            .Start();
        var traceId = parent.TraceId;
        var stoppedSessions = new List<Guid>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == Telemetry.ACTIVITY_SOURCE_NAME,
            Sample = (ref ActivityCreationOptions<ActivityContext> options) =>
                options.TraceId == traceId && options.Name == nameof(MatchSession)
                    ? ActivitySamplingResult.AllData
                    : ActivitySamplingResult.None,
            ActivityStopped = activity =>
            {
                if (activity.TraceId == traceId
                    && activity.OperationName == nameof(MatchSession)
                    && activity.GetTagItem("match.id") is Guid id)
                {
                    stoppedSessions.Add(id);
                }
            },
        };
        ActivitySource.AddActivityListener(listener);

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Returns(MatchVersion.Default);
        match.Setup(x => x.Apply(batches))
            .Throws(failure);

        var matchFactory = new Mock<IMatchFactory>(MockBehavior.Strict);
        matchFactory.Setup(x => x.Create<ReplicaMatch>(matchId))
            .Returns(match.Object);

        var loading = new Mock<ILoadingAccessor>(MockBehavior.Strict);
        loading.Setup(x => x.GetContextAsync(
                It.Is<MatchLoadingContextRequest>(request => request.MatchId == matchId),
                token))
            .ReturnsAsync(loadingContext);

        var accessor = new Mock<IRestorationAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchRestorationContextRequest>(request =>
                    request.MatchId == matchId
                    && request.AfterVersion == MatchVersion.Default),
                token))
            .ReturnsAsync(new MatchRestorationContext(matchId, batches));

        var notifications = new List<MatchEngineFailedEvent>();
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<MatchEngineFailedEvent>(e =>
                    e.MatchId == matchId && e.MatchVersion == MatchVersion.Default),
                token))
            .Callback<MatchEngineFailedEvent, CancellationToken>((message, _) =>
                notifications.Add(message))
            .Returns(Task.CompletedTask);

        var factory = new MatchSessionFactory<ReplicaMatch>(
            matchFactory.Object,
            [],
            loading.Object,
            accessor.Object,
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() => factory.CreateAsync(matchId, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<EngineException>()
            .Which.Should().BeSameAs(failure);
        var notification = notifications.Should().ContainSingle().Which;
        notification.SessionId.Value.Should().NotBeEmpty();
        notification.Exception.Should().BeSameAs(failure);
        stoppedSessions.Should().Equal(matchId.Value);
    }

    [Fact(DisplayName = "Cannot run the next loader after cancellation.")]
    [Trait("Category", "Unit")]
    public async Task CannotRunNextLoaderAfterCancellationAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;

        var matchId = new MatchId(Guid.NewGuid());
        var loadingContext = new MatchLoadingContext(
            Mock.Of<IGameProfile>(MockBehavior.Strict),
            new MatchSnapshot(matchId, MatchStatus.Created, MatchVersion.Default, new(3), new([], []), []));

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);

        var matchFactory = new Mock<IMatchFactory>(MockBehavior.Strict);
        matchFactory.Setup(x => x.Create<MasterMatch>(matchId))
            .Returns(match.Object);

        var loading = new Mock<ILoadingAccessor>(MockBehavior.Strict);
        loading.Setup(x => x.GetContextAsync(
                It.Is<MatchLoadingContextRequest>(request => request.MatchId == matchId),
                token))
            .ReturnsAsync(loadingContext);

        var loader = new Mock<IMatchLoader>(MockBehavior.Strict);
        loader.Setup(x => x.Load(match.Object, loadingContext))
            .Callback(cancellation.Cancel);

        var factory = new MatchSessionFactory<MasterMatch>(
            matchFactory.Object,
            [loader.Object, Mock.Of<IMatchLoader>(MockBehavior.Strict)],
            loading.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() => factory.CreateAsync(matchId, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<OperationCanceledException>()
            .Which.CancellationToken.Should().Be(token);
    }
}
