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
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

using IMatchDispatcher = IApplicationDispatcher<IMatchApplicationEvent>;
using IRestorationAccessor =
    IMatchContextAccessor<MatchRestorationContextRequest, MatchRestorationContext>;
using ISessionLogger = ICoreLogger<MatchSession>;

public sealed class MatchSessionFactoryTests
{
    [Fact(DisplayName = "Accepts the dependencies for creating match sessions.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var factory = new MatchSessionFactory<ReplicaMatch>(
            Mock.Of<IMatchFactory>(MockBehavior.Strict),
            [],
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Assert
        factory.Should().NotBeNull();
    }

    [Fact(DisplayName = "Requires a match factory.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutGameFactory()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSessionFactory<ReplicaMatch>(
                null!,
                [],
                Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
                Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
                Mock.Of<ISessionLogger>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a collection of loaders.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutLoaders()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSessionFactory<ReplicaMatch>(
                Mock.Of<IMatchFactory>(MockBehavior.Strict),
                null!,
                Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
                Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
                Mock.Of<ISessionLogger>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a restoration context accessor.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutContextAccessor()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSessionFactory<ReplicaMatch>(
                Mock.Of<IMatchFactory>(MockBehavior.Strict),
                [],
                null!,
                Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
                Mock.Of<ISessionLogger>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a dispatcher.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutDispatcher()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSessionFactory<ReplicaMatch>(
                Mock.Of<IMatchFactory>(MockBehavior.Strict),
                [],
                Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
                null!,
                Mock.Of<ISessionLogger>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a logger.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutLogger()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSessionFactory<ReplicaMatch>(
                Mock.Of<IMatchFactory>(MockBehavior.Strict),
                [],
                Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
                Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can run loaders in order and await history before returning.")]
    [Trait("Category", "Unit")]
    public async Task CanRunLoadersBeforeRestoringHistoryAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var loadedVersion = new MatchVersion(3);
        var restoredVersion = new MatchVersion(4);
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

        var firstLoader = new Mock<IMatchLoader>(MockBehavior.Strict);
        firstLoader.Setup(x => x.LoadAsync(match.Object, token))
            .Callback(() => calls.Add("first loader"))
            .Returns(Task.CompletedTask);

        var secondLoader = new Mock<IMatchLoader>(MockBehavior.Strict);
        secondLoader.Setup(x => x.LoadAsync(match.Object, token))
            .Callback(() => calls.Add("second loader"))
            .Returns(Task.CompletedTask);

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
            "first loader",
            "second loader",
            nameof(IRestorationAccessor.GetContextAsync),
            nameof(IMatch.Apply),
            nameof(IMatchDispatcher.PublishAsync));
    }

    [Fact(DisplayName = "Passes a loader engine failure through without aborting.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesLoadEngineFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var match = Mock.Of<IMatch>(MockBehavior.Strict);

        var matchFactory = new Mock<IMatchFactory>(MockBehavior.Strict);
        matchFactory.Setup(x => x.Create<MasterMatch>(matchId))
            .Returns(match);

        var loader = new Mock<IMatchLoader>(MockBehavior.Strict);
        loader.Setup(x => x.LoadAsync(match, token))
            .Throws<EngineException>();

        var factory = new MatchSessionFactory<MasterMatch>(
            matchFactory.Object,
            [loader.Object, Mock.Of<IMatchLoader>(MockBehavior.Strict)],
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            factory.CreateAsync(matchId, token));

        // Assert
        exception.Should().BeOfType<EngineException>();
    }

    [Fact(DisplayName = "Cannot return a session after replay fails and can release it before returning.")]
    [Trait("Category", "Unit")]
    public async Task CannotReturnSessionAfterFailedReplayAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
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

    [Fact(DisplayName = "Passes a loader read failure through without aborting.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesLoadReadFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var match = Mock.Of<IMatch>(MockBehavior.Strict);

        var matchFactory = new Mock<IMatchFactory>(MockBehavior.Strict);
        matchFactory.Setup(x => x.Create<MasterMatch>(matchId))
            .Returns(match);

        var loader = new Mock<IMatchLoader>(MockBehavior.Strict);
        loader.Setup(x => x.LoadAsync(match, token))
            .Throws<IOException>();

        var factory = new MatchSessionFactory<MasterMatch>(
            matchFactory.Object,
            [loader.Object],
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            factory.CreateAsync(matchId, token));

        // Assert
        exception.Should().BeOfType<IOException>();
    }

    [Fact(DisplayName = "Passes loader cancellation through without aborting.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesLoadCancellationAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;

        var matchId = new MatchId(Guid.NewGuid());
        var match = Mock.Of<IMatch>(MockBehavior.Strict);

        var matchFactory = new Mock<IMatchFactory>(MockBehavior.Strict);
        matchFactory.Setup(x => x.Create<MasterMatch>(matchId))
            .Returns(match);

        var loader = new Mock<IMatchLoader>(MockBehavior.Strict);
        loader.Setup(x => x.LoadAsync(match, token))
            .Callback(() => cancellation.Cancel())
            .Returns(() => Task.FromCanceled(token));

        var factory = new MatchSessionFactory<MasterMatch>(
            matchFactory.Object,
            [loader.Object, Mock.Of<IMatchLoader>(MockBehavior.Strict)],
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            factory.CreateAsync(matchId, token));

        // Assert
        exception.Should().BeOfType<TaskCanceledException>();
    }
}
