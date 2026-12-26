using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Engine.Results;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

using IMatchDispatcher = IApplicationDispatcher<IMatchApplicationEvent>;
using ISessionLogger = ICoreLogger<MatchSession>;
using IRestorationAccessor =
    IMatchContextAccessor<MatchRestorationContextRequest, MatchRestorationContext>;

public sealed class MatchSessionTests
{
    private static readonly TimeSpan s_waitTimeout = TimeSpan.FromSeconds(5);

    [Fact(DisplayName = "Can be created with a match identity, state, and version.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var version = new MatchVersion(6);
        var state = Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict);

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Returns(version);
        match.SetupGet(x => x.State)
            .Returns(state);

        // Act
        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>());

        // Assert
        session.MatchId.Should().Be(matchId);
        session.Id.Value.Should().NotBeEmpty();
        session.Version.Should().Be(version);
        session.State.Should().BeSameAs(state);
    }

    [Fact(DisplayName = "Requires a match.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutMatch()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSession(
                null!,
                Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
                Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
                Mock.Of<ISessionLogger>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a restoration context accessor.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutRestorationContextAccessor()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchSession(
                Mock.Of<IMatch>(MockBehavior.Strict),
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
            new MatchSession(
                Mock.Of<IMatch>(MockBehavior.Strict),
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
            new MatchSession(
                Mock.Of<IMatch>(MockBehavior.Strict),
                Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
                Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Starts a created match without rereading history.")]
    [Trait("Category", "Unit")]
    public async Task StartsCreatedMatchAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var batch = new TestBatch(new(1));

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.State)
            .Returns(state.Object);
        match.Setup(x => x.Start())
            .Returns(new ExecutedResult(batch));

        var notifications = new List<IMatchApplicationEvent>();
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<MatchRunningEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.InitialEventsBatch, batch)),
                token))
            .Callback<IMatchApplicationEvent, CancellationToken>((message, _) =>
                notifications.Add(message))
            .Returns(Task.CompletedTask);

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        await session.StartAsync(token);

        // Assert
        notifications.Should().ContainSingle();
    }

    [Fact(DisplayName = "Leaves restored matches running when asked to start.")]
    [Trait("Category", "Unit")]
    public async Task SkipsStartForRestoredMatchAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Running);

        var stateReads = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.State)
            .Callback(() => stateReads++)
            .Returns(state.Object);

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        await session.StartAsync(token);

        // Assert
        stateReads.Should().Be(1);
    }

    [Fact(DisplayName = "Can use the session after cancellation during startup publication.")]
    [Trait("Category", "Unit")]
    public async Task CanUseSessionAfterStartupPublicationCancellationAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;

        var matchId = new MatchId(Guid.NewGuid());
        var batch = new TestBatch(new(1));

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupSequence(x => x.Status)
            .Returns(MatchStatus.Created)
            .Returns(MatchStatus.Running);

        var startCalls = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.State)
            .Returns(state.Object);
        match.Setup(x => x.Start())
            .Callback(() => startCalls++)
            .Returns(new ExecutedResult(batch));

        var publishCalls = 0;
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<MatchRunningEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.InitialEventsBatch, batch)),
                token))
            .Callback(() =>
            {
                publishCalls++;
                cancellation.Cancel();
            })
            .Returns(() => Task.FromCanceled(token));

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var startup = session.StartAsync(token);
        var exception = await Record.ExceptionAsync(() => startup);
        await session.StartAsync(TestContext.Current.CancellationToken);
        var stateReads = state.Invocations.Count;

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<TaskCanceledException>()
            .Which.CancellationToken.Should().Be(token);
        startup.IsCanceled.Should().BeTrue();
        stateReads.Should().Be(2);
        startCalls.Should().Be(1);
        publishCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Can use the session after an error during startup publication.")]
    [Trait("Category", "Unit")]
    public async Task CanUseSessionAfterStartupPublicationErrorAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var batch = new TestBatch(new(1));
        var failure = new IOException("Startup batch append failed.");

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupSequence(x => x.Status)
            .Returns(MatchStatus.Created)
            .Returns(MatchStatus.Running);

        var startCalls = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.State)
            .Returns(state.Object);
        match.Setup(x => x.Start())
            .Callback(() => startCalls++)
            .Returns(new ExecutedResult(batch));

        var publishCalls = 0;
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<MatchRunningEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.InitialEventsBatch, batch)),
                token))
            .Callback(() => publishCalls++)
            .Returns(Task.FromException(failure));

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() => session.StartAsync(token));
        await session.StartAsync(token);
        var stateReads = state.Invocations.Count;

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<IOException>()
            .Which.Should().BeSameAs(failure);
        stateReads.Should().Be(2);
        startCalls.Should().Be(1);
        publishCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot start after an engine failure and can report the failed session.")]
    [Trait("Category", "Unit")]
    public async Task CannotStartAfterEngineFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var failure = new EngineException("Startup failed.");
        var publication = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Returns(MatchVersion.Default);
        match.SetupGet(x => x.State)
            .Returns(state.Object);
        match.Setup(x => x.Start())
            .Throws(failure);

        var notifications = new List<MatchEngineFailedEvent>();
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<MatchEngineFailedEvent>(e =>
                    e.MatchId == matchId && e.MatchVersion == MatchVersion.Default),
                token))
            .Callback<MatchEngineFailedEvent, CancellationToken>((message, _) =>
                notifications.Add(message))
            .Returns(publication.Task);

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var start = session.StartAsync(token);
        var startWasPending = !start.IsCompleted;
        publication.SetResult();
        var exception = await Record.ExceptionAsync(() => start.WaitAsync(s_waitTimeout, token));
        var retry = await Record.ExceptionAsync(() => session.StartAsync(token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<EngineException>()
            .Which.Should().BeSameAs(failure);
        retry.Should().NotBeNull()
            .And.BeOfType<ObjectDisposedException>();
        startWasPending.Should().BeTrue();
        notifications.Should().Equal(
            new MatchEngineFailedEvent(matchId, MatchVersion.Default, session.Id, failure));
    }

    [Fact(DisplayName = "Reports execution after publishing the original batch once.")]
    [Trait("Category", "Unit")]
    public async Task ReportsExecutedAfterPublicationAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);
        var version = new MatchVersion(7);
        var batch = new TestBatch(version);
        var publication = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var executeCalls = 0;
        var versionReads = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Callback(() => versionReads++)
            .Returns(new MatchVersion(12));
        match.Setup(x => x.Execute(command))
            .Callback(() => executeCalls++)
            .Returns(new ExecutedResult(batch));

        var publishCalls = 0;
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId
                    && e.MatchVersion == version
                    && ReferenceEquals(e.Batch, batch)),
                token))
            .Callback(() => publishCalls++)
            .Returns(publication.Task);

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var execution = session.ExecuteAsync(command, token);
        var completedBeforePublication = execution.IsCompleted;
        publication.SetResult();
        var result = await execution.WaitAsync(token);

        // Assert
        completedBeforePublication.Should().BeFalse();
        executeCalls.Should().Be(1);
        publishCalls.Should().Be(1);
        versionReads.Should().Be(0);
        result.Status.Should().Be(CommandStatus.Executed);
        result.Version.Should().Be(version);
        result.StatusCode.Should().Be(CommandReason.NONE);
    }

    [Fact(DisplayName = "Waits for the rejection notice and reports its reason.")]
    [Trait("Category", "Unit")]
    public async Task ReportsRejectedAfterPublicationAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);
        var version = new MatchVersion(6);
        var statusCode = 1207;
        var publication = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var executeCalls = 0;
        var versionReads = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Callback(() => versionReads++)
            .Returns(new MatchVersion(12));
        match.Setup(x => x.Execute(command))
            .Callback(() => executeCalls++)
            .Returns(new RejectedResult(version, statusCode));

        var publishCalls = 0;
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<MatchCommandDeclinedEvent>(e =>
                    e.MatchId == matchId
                    && e.MatchVersion == version
                    && e.StatusCode == statusCode
                    && ReferenceEquals(e.Command, command)),
                token))
            .Callback(() => publishCalls++)
            .Returns(publication.Task);

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var execution = session.ExecuteAsync(command, token);
        var completedBeforePublication = execution.IsCompleted;
        publication.SetResult();
        var result = await execution.WaitAsync(token);

        // Assert
        completedBeforePublication.Should().BeFalse();
        executeCalls.Should().Be(1);
        publishCalls.Should().Be(1);
        versionReads.Should().Be(0);
        result.Status.Should().Be(CommandStatus.Rejected);
        result.Version.Should().Be(version);
        result.StatusCode.Should().Be(statusCode);
    }

    [Fact(DisplayName = "Reports preparation at the engine version and publishes once.")]
    [Trait("Category", "Unit")]
    public async Task ReportsPreparedAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);
        var version = new MatchVersion(6);

        var executeCalls = 0;
        var versionReads = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Callback(() => versionReads++)
            .Returns(new MatchVersion(12));
        match.Setup(x => x.Execute(command))
            .Callback(() => executeCalls++)
            .Returns(new PreparedResult(version));

        var publishCalls = 0;
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<MatchCommandPreparedEvent>(e =>
                    e.MatchId == matchId
                    && e.MatchVersion == version
                    && ReferenceEquals(e.Command, command)),
                token))
            .Callback(() => publishCalls++)
            .Returns(Task.CompletedTask);

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var result = await session.ExecuteAsync(command, token);

        // Assert
        executeCalls.Should().Be(1);
        publishCalls.Should().Be(1);
        versionReads.Should().Be(0);
        result.Status.Should().Be(CommandStatus.Prepared);
        result.Version.Should().Be(version);
        result.StatusCode.Should().Be(CommandReason.NONE);
    }

    [Fact(DisplayName = "Serializes commands through publication in the same session.")]
    [Trait("Category", "Unit")]
    public async Task WaitsForPreviousCommandPublicationAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var firstCommand = new TestCommand(matchId, PlayerId.System);
        var secondCommand = new TestCommand(matchId, new(Guid.NewGuid()));
        var firstBatch = new TestBatch(new(7));
        var secondBatch = new TestBatch(new(8));
        var publicationStarted = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var publication = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var calls = new ConcurrentQueue<(ICommand Command, bool PublicationCompleted)>();
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.Setup(x => x.Execute(firstCommand))
            .Callback(() => calls.Enqueue((firstCommand, publication.Task.IsCompleted)))
            .Returns(new ExecutedResult(firstBatch));
        match.Setup(x => x.Execute(secondCommand))
            .Callback(() => calls.Enqueue((secondCommand, publication.Task.IsCompleted)))
            .Returns(new ExecutedResult(secondBatch));

        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.Batch, firstBatch)),
                token))
            .Callback(() => publicationStarted.SetResult())
            .Returns(publication.Task);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.Batch, secondBatch)),
                token))
            .Returns(Task.CompletedTask);

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var firstExecution = session.ExecuteAsync(firstCommand, token);
        Task<CommandResult> secondExecution;
        bool secondWasWaiting;

        try
        {
            await Task.WhenAny(publicationStarted.Task, firstExecution)
                .WaitAsync(s_waitTimeout, token);
            secondExecution = session.ExecuteAsync(secondCommand, token);
            secondWasWaiting = !secondExecution.IsCompleted;
        }
        finally
        {
            publication.SetResult();
        }

        var results = await Task.WhenAll(firstExecution, secondExecution)
            .WaitAsync(s_waitTimeout, token);

        // Assert
        secondWasWaiting.Should().BeTrue();
        calls.Should().Equal((firstCommand, false), (secondCommand, true));
        results.Should().Equal(
            new CommandResult(CommandStatus.Executed, firstBatch.MatchVersion),
            new CommandResult(CommandStatus.Executed, secondBatch.MatchVersion));
    }

    [Fact(DisplayName = "Cancels one waiting command and then executes the next.")]
    [Trait("Category", "Unit")]
    public async Task CancelsWaitingCommandWithoutBlockingNextAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;
        var testToken = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var firstCommand = new TestCommand(matchId, PlayerId.System);
        var waitingCommand = new TestCommand(matchId, new(Guid.NewGuid()));
        var nextCommand = new TestCommand(matchId, new(Guid.NewGuid()));
        var firstBatch = new TestBatch(new(7));
        var nextBatch = new TestBatch(new(8));
        var publicationStarted = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var publication = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var calls = new ConcurrentQueue<(ICommand Command, bool PublicationCompleted)>();
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.Setup(x => x.Execute(firstCommand))
            .Callback(() => calls.Enqueue((firstCommand, publication.Task.IsCompleted)))
            .Returns(new ExecutedResult(firstBatch));
        match.Setup(x => x.Execute(nextCommand))
            .Callback(() => calls.Enqueue((nextCommand, publication.Task.IsCompleted)))
            .Returns(new ExecutedResult(nextBatch));

        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.Batch, firstBatch)),
                testToken))
            .Callback(() => publicationStarted.SetResult())
            .Returns(publication.Task);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.Batch, nextBatch)),
                testToken))
            .Returns(Task.CompletedTask);

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var firstExecution = session.ExecuteAsync(firstCommand, testToken);
        Task<CommandResult> nextExecution;
        Exception? exception;
        bool commandWasWaiting;
        bool nextWasWaiting;

        try
        {
            await Task.WhenAny(publicationStarted.Task, firstExecution)
                .WaitAsync(s_waitTimeout, testToken);
            var waitingExecution = session.ExecuteAsync(waitingCommand, token);
            commandWasWaiting = !waitingExecution.IsCompleted;
            cancellation.Cancel();
            exception = await Record.ExceptionAsync(() =>
                waitingExecution.WaitAsync(s_waitTimeout, testToken));

            nextExecution = session.ExecuteAsync(nextCommand, testToken);
            nextWasWaiting = !nextExecution.IsCompleted;
        }
        finally
        {
            publication.SetResult();
        }

        var results = await Task.WhenAll(firstExecution, nextExecution)
            .WaitAsync(s_waitTimeout, testToken);

        // Assert
        commandWasWaiting.Should().BeTrue();
        exception.Should().BeOfType<OperationCanceledException>();
        nextWasWaiting.Should().BeTrue();
        calls.Should().Equal((firstCommand, false), (nextCommand, true));
        results.Should().Equal(
            new CommandResult(CommandStatus.Executed, firstBatch.MatchVersion),
            new CommandResult(CommandStatus.Executed, nextBatch.MatchVersion));
    }

    [Fact(DisplayName = "Can keep executing after a batch is published with a canceled caller token.")]
    [Trait("Category", "Unit")]
    public async Task CanKeepExecutingAfterSuccessfulPublicationWithCancellationAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;
        var nextToken = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);
        var nextCommand = new TestCommand(matchId, new(Guid.NewGuid()));
        var batch = new TestBatch(new(7));
        var nextBatch = new TestBatch(new(8));

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.Setup(x => x.Execute(command))
            .Returns(new ExecutedResult(batch));
        match.Setup(x => x.Execute(nextCommand))
            .Returns(new ExecutedResult(nextBatch));

        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.Batch, batch)),
                token))
            .Callback(() => cancellation.Cancel())
            .Returns(Task.CompletedTask);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.Batch, nextBatch)),
                nextToken))
            .Returns(Task.CompletedTask);

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var execution = await session.ExecuteAsync(command, token);
        var nextExecution = await session.ExecuteAsync(nextCommand, nextToken);

        // Assert
        token.IsCancellationRequested.Should().BeTrue();
        execution.Should().Be(new CommandResult(CommandStatus.Executed, batch.MatchVersion));
        nextExecution.Should().Be(new CommandResult(CommandStatus.Executed, nextBatch.MatchVersion));
    }

    [Fact(DisplayName = "Can execute another command after an error during batch publication.")]
    [Trait("Category", "Unit")]
    public async Task CanExecuteAfterCommandPublicationErrorAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);
        var nextCommand = new TestCommand(matchId, new(Guid.NewGuid()));
        var batch = new TestBatch(new(7));
        var nextBatch = new TestBatch(new(8));
        var failure = new IOException("Command batch append failed.");

        var executeCalls = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.Setup(x => x.Execute(command))
            .Callback(() => executeCalls++)
            .Returns(new ExecutedResult(batch));
        match.Setup(x => x.Execute(nextCommand))
            .Returns(new ExecutedResult(nextBatch));

        var publishCalls = 0;
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.Batch, batch)),
                token))
            .Callback(() => publishCalls++)
            .Returns(Task.FromException(failure));
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.Batch, nextBatch)),
                token))
            .Returns(Task.CompletedTask);

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() => session.ExecuteAsync(command, token));
        var nextResult = await session.ExecuteAsync(nextCommand, token);

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<IOException>()
            .Which.Should().BeSameAs(failure);
        nextResult.Should().Be(new CommandResult(CommandStatus.Executed, nextBatch.MatchVersion));
        executeCalls.Should().Be(1);
        publishCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Can execute another command after cancellation during batch publication.")]
    [Trait("Category", "Unit")]
    public async Task CanExecuteAfterCommandPublicationCancellationAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;

        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);
        var nextCommand = new TestCommand(matchId, new(Guid.NewGuid()));
        var batch = new TestBatch(new(7));
        var nextBatch = new TestBatch(new(8));

        var executeCalls = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.Setup(x => x.Execute(command))
            .Callback(() => executeCalls++)
            .Returns(new ExecutedResult(batch));
        match.Setup(x => x.Execute(nextCommand))
            .Returns(new ExecutedResult(nextBatch));

        var publishCalls = 0;
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.Batch, batch)),
                token))
            .Callback(() =>
            {
                publishCalls++;
                cancellation.Cancel();
            })
            .Returns(() => Task.FromCanceled(token));
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.Batch, nextBatch)),
                TestContext.Current.CancellationToken))
            .Returns(Task.CompletedTask);

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var execution = session.ExecuteAsync(command, token);
        var exception = await Record.ExceptionAsync(() => execution);
        var nextResult = await session.ExecuteAsync(nextCommand, TestContext.Current.CancellationToken);

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<TaskCanceledException>()
            .Which.CancellationToken.Should().Be(token);
        execution.IsCanceled.Should().BeTrue();
        nextResult.Should().Be(new CommandResult(CommandStatus.Executed, nextBatch.MatchVersion));
        executeCalls.Should().Be(1);
        publishCalls.Should().Be(1);
    }

    [Fact(DisplayName = "A disposed session rejects a command before execution.")]
    [Trait("Category", "Unit")]
    public async Task RejectsCommandAfterDisposalAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        using var session = new MatchSession(
            Mock.Of<IMatch>(MockBehavior.Strict),
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));
        session.Dispose();

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(
                new TestCommand(new(Guid.NewGuid()), PlayerId.System),
                token));

        // Assert
        exception.Should().BeOfType<ObjectDisposedException>();
    }

    [Fact(DisplayName = "A missing command is rejected before execution.")]
    [Trait("Category", "Unit")]
    public async Task RejectsMissingCommandAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        using var session = new MatchSession(
            Mock.Of<IMatch>(MockBehavior.Strict),
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(null!, token));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot execute a command with an already canceled token.")]
    [Trait("Category", "Unit")]
    public async Task CannotExecuteCommandWhenAlreadyCanceledAsync()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);

        using var session = new MatchSession(
            Mock.Of<IMatch>(MockBehavior.Strict),
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(
                new TestCommand(new(Guid.NewGuid()), PlayerId.System),
                token));

        // Assert
        exception.Should().BeOfType<OperationCanceledException>();
    }

    [Fact(DisplayName = "Cannot use the session after cancellation interrupts engine failure handling.")]
    [Trait("Category", "Unit")]
    public async Task CannotUseSessionWhenEngineFailureHandlingIsCanceledAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;

        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);
        var version = new MatchVersion(7);
        var failure = new EngineException("Command execution failed.");

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Returns(version);
        match.Setup(x => x.Execute(command))
            .Callback(() => cancellation.Cancel())
            .Throws(failure);

        var notifications = new List<MatchEngineFailedEvent>();
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<MatchEngineFailedEvent>(e =>
                    e.MatchId == matchId && e.MatchVersion == version),
                token))
            .Callback<MatchEngineFailedEvent, CancellationToken>((message, _) =>
                notifications.Add(message))
            .Returns(() => Task.FromCanceled(token));

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() => session.ExecuteAsync(command, token));
        var retry = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(command, TestContext.Current.CancellationToken));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<TaskCanceledException>()
            .Which.CancellationToken.Should().Be(token);
        retry.Should().NotBeNull()
            .And.BeOfType<ObjectDisposedException>();
        notifications.Should().Equal(
            new MatchEngineFailedEvent(matchId, version, session.Id, failure));
    }

    [Fact(DisplayName = "Cannot reuse the session when the engine failure handler also fails.")]
    [Trait("Category", "Unit")]
    public async Task CannotReuseSessionAfterSecondaryFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);
        var version = new MatchVersion(7);
        var engineFailure = new EngineException("Command execution failed.");
        var handlingFailure = new IOException("Could not record the failure.");

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Returns(version);
        match.Setup(x => x.Execute(command))
            .Throws(engineFailure);

        var notifications = new List<MatchEngineFailedEvent>();
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<MatchEngineFailedEvent>(e =>
                    e.MatchId == matchId && e.MatchVersion == version),
                token))
            .Callback<MatchEngineFailedEvent, CancellationToken>((message, _) =>
                notifications.Add(message))
            .Returns(Task.FromException(handlingFailure));

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(command, token).WaitAsync(s_waitTimeout, token));
        var retry = await Record.ExceptionAsync(() => session.SynchronizeAsync(token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<IOException>()
            .Which.Should().BeSameAs(handlingFailure);
        retry.Should().NotBeNull()
            .And.BeOfType<ObjectDisposedException>();
        notifications.Should().Equal(
            new MatchEngineFailedEvent(matchId, version, session.Id, engineFailure));
    }

    [Fact(DisplayName = "Passes a system failure through without aborting.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesNullReferenceAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var command = new TestCommand(new(Guid.NewGuid()), PlayerId.System);

        var executeCalls = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.Setup(x => x.Execute(command))
            .Callback(() => executeCalls++)
            .Throws<NullReferenceException>();

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(command, token));

        // Assert
        exception.Should().BeOfType<NullReferenceException>();
        executeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "An unsupported engine result fails without publication.")]
    [Trait("Category", "Unit")]
    public async Task RejectsUnsupportedEngineResultAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var command = new TestCommand(new(Guid.NewGuid()), PlayerId.System);

        var executeCalls = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.Setup(x => x.Execute(command))
            .Callback(() => executeCalls++)
            .Returns(Mock.Of<IEngineResult>(MockBehavior.Strict));

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(command, token));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        executeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot execute a waiting command after a subscriber raises an engine exception.")]
    [Trait("Category", "Unit")]
    public async Task CannotExecuteWaitingCommandAfterSubscriberEngineExceptionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);
        var batch = new TestBatch(new(7));
        var failure = new EngineException("A batch subscriber failed.");
        var publication = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var failureHandling = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var executeCalls = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Returns(batch.MatchVersion);
        match.Setup(x => x.Execute(command))
            .Callback(() => executeCalls++)
            .Returns(new ExecutedResult(batch));

        var publishCalls = 0;
        var notifications = new ConcurrentQueue<MatchEngineFailedEvent>();
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.Batch, batch)),
                token))
            .Callback(() => publishCalls++)
            .Returns(publication.Task);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<MatchEngineFailedEvent>(e =>
                    e.MatchId == matchId && e.MatchVersion == batch.MatchVersion),
                token))
            .Callback<MatchEngineFailedEvent, CancellationToken>((message, _) =>
                notifications.Enqueue(message))
            .Returns(failureHandling.Task);

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var execution = session.ExecuteAsync(command, token);
        var waiting = session.ExecuteAsync(new TestCommand(matchId, new(Guid.NewGuid())), token);
        var commandWasWaiting = !waiting.IsCompleted;
        publication.SetException(failure);
        var rejection = await Record.ExceptionAsync(() => waiting.WaitAsync(s_waitTimeout, token));
        var executionWasWaiting = !execution.IsCompleted;
        failureHandling.SetResult();
        var exception = await Record.ExceptionAsync(() => execution.WaitAsync(s_waitTimeout, token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<EngineException>()
            .Which.Should().BeSameAs(failure);
        commandWasWaiting.Should().BeTrue();
        executionWasWaiting.Should().BeTrue();
        rejection.Should().NotBeNull()
            .And.BeOfType<ObjectDisposedException>();
        executeCalls.Should().Be(1);
        publishCalls.Should().Be(1);
        notifications.Should().Equal(
            new MatchEngineFailedEvent(matchId, batch.MatchVersion, session.Id, failure));
    }

    [Fact(DisplayName = "Reads after the current version and reports new batches.")]
    [Trait("Category", "Unit")]
    public async Task SynchronizesFromCurrentVersionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var initial = new MatchVersion(100);
        var restored = new MatchVersion(102);
        var advanced = new MatchVersion(103);
        var first = new BatchesCollection(
            [new TestBatch(new(101)), new TestBatch(restored)]);
        var last = new BatchesCollection([new TestBatch(advanced)]);
        var version = initial;

        var applied = new List<BatchesCollection>();
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Returns(() => version);
        match.Setup(x => x.Apply(It.Is<BatchesCollection>(value => value == first)))
            .Callback<BatchesCollection>(value =>
            {
                applied.Add(value);
                version = restored;
            });
        match.Setup(x => x.Apply(It.Is<BatchesCollection>(value => value == last)))
            .Callback<BatchesCollection>(value =>
            {
                applied.Add(value);
                version = advanced;
            });

        var requested = new List<MatchVersion>();
        var accessor = new Mock<IRestorationAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchRestorationContextRequest>(request =>
                    request.MatchId == matchId && request.AfterVersion == initial),
                token))
            .Callback(() => requested.Add(initial))
            .ReturnsAsync(new MatchRestorationContext(matchId, first));
        accessor.SetupSequence(x => x.GetContextAsync(
                It.Is<MatchRestorationContextRequest>(request =>
                    request.MatchId == matchId && request.AfterVersion == restored),
                token))
            .Returns(() =>
            {
                requested.Add(restored);
                return Task.FromResult(
                    new MatchRestorationContext(matchId, new BatchesCollection([])));
            })
            .Returns(() =>
            {
                requested.Add(restored);
                return Task.FromResult(new MatchRestorationContext(matchId, last));
            });

        var notifications = new List<IMatchApplicationEvent>();
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<IMatchApplicationEvent>(message => message is MatchRestoredEvent),
                token))
            .Callback<IMatchApplicationEvent, CancellationToken>((message, _) =>
                notifications.Add(message))
            .Returns(Task.CompletedTask);

        using var session = new MatchSession(
            match.Object,
            accessor.Object,
            dispatcher.Object,
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        await session.SynchronizeAsync(token);
        await session.SynchronizeAsync(token);
        var afterEmpty = session.Version;
        var notificationsAfterEmpty = notifications.ToArray();
        await session.SynchronizeAsync(token);

        // Assert
        requested.Should().Equal(initial, restored, restored);
        applied.Should().HaveCount(2);
        applied[0].Should().BeSameAs(first);
        applied[1].Should().BeSameAs(last);
        afterEmpty.Should().Be(restored);
        session.Version.Should().Be(advanced);
        notificationsAfterEmpty.Should().Equal(new MatchRestoredEvent(matchId, restored));
        notifications.Should().Equal(
            new MatchRestoredEvent(matchId, restored),
            new MatchRestoredEvent(matchId, advanced));
    }

    [Fact(DisplayName = "Can reject a queued command while reporting a replay engine failure.")]
    [Trait("Category", "Unit")]
    public async Task CanRejectQueuedCommandDuringReplayFailureHandlingAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);
        var initial = new MatchVersion(100);
        var applied = new MatchVersion(101);
        var batches = new BatchesCollection(
            [new TestBatch(applied), new TestBatch(new(102))]);
        var failure = new EngineException("Applying the history failed.");
        var history = new TaskCompletionSource<MatchRestorationContext>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var publication = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupSequence(x => x.Version)
            .Returns(initial)
            .Returns(applied);
        match.Setup(x => x.Apply(batches))
            .Throws(failure);

        var accessor = new Mock<IRestorationAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchRestorationContextRequest>(request =>
                    request.MatchId == matchId && request.AfterVersion == initial),
                token))
            .Returns(history.Task);

        var otherMatchId = new MatchId(Guid.NewGuid());
        var otherCommand = new TestCommand(otherMatchId, PlayerId.System);
        var otherBatch = new TestBatch(new(8));

        var otherMatch = new Mock<IMatch>(MockBehavior.Strict);
        otherMatch.SetupGet(x => x.Id)
            .Returns(otherMatchId);
        otherMatch.Setup(x => x.Execute(otherCommand))
            .Returns(new ExecutedResult(otherBatch));

        var notifications = new List<MatchEngineFailedEvent>();
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<MatchEngineFailedEvent>(e =>
                    e.MatchId == matchId && e.MatchVersion == applied),
                token))
            .Callback<MatchEngineFailedEvent, CancellationToken>((message, _) =>
                notifications.Add(message))
            .Returns(publication.Task);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == otherMatchId && ReferenceEquals(e.Batch, otherBatch)),
                token))
            .Returns(Task.CompletedTask);

        using var session = new MatchSession(
            match.Object,
            accessor.Object,
            dispatcher.Object,
            Mock.Of<ISessionLogger>());
        using var otherSession = new MatchSession(
            otherMatch.Object,
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var restoration = session.SynchronizeAsync(token);
        var waiting = session.ExecuteAsync(command, token);
        var commandWasWaiting = !waiting.IsCompleted;
        history.SetResult(new MatchRestorationContext(matchId, batches));
        var rejected = await Record.ExceptionAsync(() =>
            waiting.WaitAsync(s_waitTimeout, token));
        var restorationWasWaiting = !restoration.IsCompleted;
        var otherResult = await otherSession.ExecuteAsync(otherCommand, token)
            .WaitAsync(s_waitTimeout, token);
        await session.DisposeAsync();
        publication.SetResult();
        var exception = await Record.ExceptionAsync(() =>
            restoration.WaitAsync(s_waitTimeout, token));

        // Assert
        commandWasWaiting.Should().BeTrue();
        rejected.Should().NotBeNull()
            .And.BeOfType<ObjectDisposedException>();
        restorationWasWaiting.Should().BeTrue();
        otherResult.Should().Be(new CommandResult(CommandStatus.Executed, otherBatch.MatchVersion));
        exception.Should().NotBeNull()
            .And.BeOfType<EngineException>()
            .Which.Should().BeSameAs(failure);
        notifications.Should().Equal(
            new MatchEngineFailedEvent(matchId, applied, session.Id, failure));
    }

    [Fact(DisplayName = "Reports an apply failure without a restoration notification.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesApplyFailureWithoutNotificationAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var version = new MatchVersion(100);
        var batches = new BatchesCollection([new TestBatch(new(101))]);

        var applyCalls = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Returns(version);
        match.Setup(x => x.Apply(batches))
            .Callback(() => applyCalls++)
            .Throws<InvalidOperationException>();

        var accessor = new Mock<IRestorationAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchRestorationContextRequest>(request =>
                    request.MatchId == matchId && request.AfterVersion == version),
                token))
            .ReturnsAsync(new MatchRestorationContext(matchId, batches));

        using var session = new MatchSession(
            match.Object,
            accessor.Object,
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.SynchronizeAsync(token));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        applyCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot reuse the session after an engine exception while reading history.")]
    [Trait("Category", "Unit")]
    public async Task CannotUseSessionAfterHistoryReadEngineExceptionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var version = new MatchVersion(100);
        var failure = new EngineException("Reading the history failed.");

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Returns(version);

        var accessor = new Mock<IRestorationAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchRestorationContextRequest>(request =>
                    request.MatchId == matchId && request.AfterVersion == version),
                token))
            .Returns(Task.FromException<MatchRestorationContext>(failure));

        var notifications = new List<MatchEngineFailedEvent>();
        var dispatcher = new Mock<IMatchDispatcher>(MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<MatchEngineFailedEvent>(e =>
                    e.MatchId == matchId && e.MatchVersion == version),
                token))
            .Callback<MatchEngineFailedEvent, CancellationToken>((message, _) =>
                notifications.Add(message))
            .Returns(Task.CompletedTask);

        using var session = new MatchSession(
            match.Object,
            accessor.Object,
            dispatcher.Object,
            Mock.Of<ISessionLogger>());

        // Act
        var exception = await Record.ExceptionAsync(() => session.SynchronizeAsync(token));
        var rejection = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(new TestCommand(matchId, PlayerId.System), token));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<EngineException>()
            .Which.Should().BeSameAs(failure);
        rejection.Should().NotBeNull()
            .And.BeOfType<ObjectDisposedException>();
        notifications.Should().Equal(new MatchEngineFailedEvent(matchId, version, session.Id, failure));
    }

    [Fact(DisplayName = "Reports unreadable history before applying or notifying.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesHistoryReadFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var version = new MatchVersion(100);

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Returns(version);

        var accessor = new Mock<IRestorationAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchRestorationContextRequest>(request =>
                    request.MatchId == matchId && request.AfterVersion == version),
                token))
            .Throws<InvalidOperationException>();

        using var session = new MatchSession(
            match.Object,
            accessor.Object,
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.SynchronizeAsync(token));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Reports cancellation during the history read.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesHistoryReadCancellationAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;

        var matchId = new MatchId(Guid.NewGuid());
        var version = new MatchVersion(100);

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.Version)
            .Returns(version);

        var accessor = new Mock<IRestorationAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchRestorationContextRequest>(request =>
                    request.MatchId == matchId && request.AfterVersion == version),
                token))
            .Returns(() =>
            {
                cancellation.Cancel();
                return Task.FromCanceled<MatchRestorationContext>(token);
            });

        using var session = new MatchSession(
            match.Object,
            accessor.Object,
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.SynchronizeAsync(token));

        // Assert
        exception.Should().BeOfType<TaskCanceledException>();
    }

    [Fact(DisplayName = "Rejects synchronization before reading when already cancelled.")]
    [Trait("Category", "Unit")]
    public async Task RejectsSynchronizationWhenCancelledAsync()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);

        using var session = new MatchSession(
            Mock.Of<IMatch>(MockBehavior.Strict),
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.SynchronizeAsync(token));

        // Assert
        exception.Should().BeOfType<OperationCanceledException>();
    }

    [Fact(DisplayName = "Rejects synchronization before reading after disposal.")]
    [Trait("Category", "Unit")]
    public async Task RejectsSynchronizationAfterDisposalAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        using var session = new MatchSession(
            Mock.Of<IMatch>(MockBehavior.Strict),
            Mock.Of<IRestorationAccessor>(MockBehavior.Strict),
            Mock.Of<IMatchDispatcher>(MockBehavior.Strict),
            Mock.Of<ISessionLogger>(MockBehavior.Strict));
        session.Dispose();

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.SynchronizeAsync(token));

        // Assert
        exception.Should().BeOfType<ObjectDisposedException>();
    }

    private sealed record TestCommand(MatchId MatchId, PlayerId Actor) : ICommand
    {
        public IMatchEvent YieldMatchEvent() => throw new NotSupportedException();
    }
}
