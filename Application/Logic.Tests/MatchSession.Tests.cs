using System.Collections;

using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Engine.Results;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

public sealed class MatchSessionTests
{
    [Fact(DisplayName = "Exposes the match identity, state, and version.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var gameTypeId = new GameTypeId(4);
        var version = new MatchVersion(6);
        var state = Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict);

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.SetupGet(x => x.TypeId)
            .Returns(gameTypeId);
        match.SetupGet(x => x.Version)
            .Returns(version);
        match.SetupGet(x => x.State)
            .Returns(state);

        // Act
        using var session = new MatchSession(
            match.Object,
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            Mock.Of<IApplicationDispatcher<IMatchApplicationEvent>>(
                MockBehavior.Strict));

        // Assert
        session.MatchId.Should().Be(matchId);
        session.GameTypeId.Should().Be(gameTypeId);
        session.Version.Should().Be(version);
        session.State.Should().BeSameAs(state);
    }

    [Fact(DisplayName = "Requires a match.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutMatch()
    {
        // Act
        var exception = Record.Exception(() => new MatchSession(
            null!,
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            Mock.Of<IApplicationDispatcher<IMatchApplicationEvent>>(
                MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a restoration context accessor.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutRestorationContextAccessor()
    {
        // Act
        var exception = Record.Exception(() => new MatchSession(
            Mock.Of<IMatch>(MockBehavior.Strict),
            null!,
            Mock.Of<IApplicationDispatcher<IMatchApplicationEvent>>(
                MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a dispatcher.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutDispatcher()
    {
        // Act
        var exception = Record.Exception(() => new MatchSession(
            Mock.Of<IMatch>(MockBehavior.Strict),
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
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
        var dispatcher = new Mock<IApplicationDispatcher<IMatchApplicationEvent>>(
            MockBehavior.Strict);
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
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            dispatcher.Object);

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
        var dispatcher = new Mock<IApplicationDispatcher<IMatchApplicationEvent>>(
            MockBehavior.Strict);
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
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            dispatcher.Object);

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
        var dispatcher = new Mock<IApplicationDispatcher<IMatchApplicationEvent>>(
            MockBehavior.Strict);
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
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            dispatcher.Object);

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

    [Fact(DisplayName = "A disposed session rejects a command before execution.")]
    [Trait("Category", "Unit")]
    public async Task RejectsCommandAfterDisposalAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);

        using var session = new MatchSession(
            Mock.Of<IMatch>(MockBehavior.Strict),
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            Mock.Of<IApplicationDispatcher<IMatchApplicationEvent>>(
                MockBehavior.Strict));
        session.Dispose();

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(command, token));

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
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            Mock.Of<IApplicationDispatcher<IMatchApplicationEvent>>(
                MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(null!, token));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "A pre-cancelled command never reaches the engine.")]
    [Trait("Category", "Unit")]
    public async Task RejectsCancelledCommandBeforeExecutionAsync()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);
        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);

        using var session = new MatchSession(
            Mock.Of<IMatch>(MockBehavior.Strict),
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            Mock.Of<IApplicationDispatcher<IMatchApplicationEvent>>(
                MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(command, token));

        // Assert
        exception.Should().BeOfType<OperationCanceledException>();
    }

    [Fact(DisplayName = "An engine exception reaches the caller without publication.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesEngineExceptionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);

        var executeCalls = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.Setup(x => x.Execute(command))
            .Callback(() => executeCalls++)
            .Throws<InvalidOperationException>();

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            Mock.Of<IApplicationDispatcher<IMatchApplicationEvent>>(
                MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(command, token));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        executeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "An unsupported engine result fails without publication.")]
    [Trait("Category", "Unit")]
    public async Task RejectsUnsupportedEngineResultAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);

        var executeCalls = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.Setup(x => x.Execute(command))
            .Callback(() => executeCalls++)
            .Returns(Mock.Of<IEngineResult>(MockBehavior.Strict));

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            Mock.Of<IApplicationDispatcher<IMatchApplicationEvent>>(
                MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            session.ExecuteAsync(command, token));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        executeCalls.Should().Be(1);
    }

    [Fact(DisplayName = "A faulted publication fails execution without retry.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesPublicationFailureWithoutRetryAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);
        var batch = new TestBatch(new(7));
        var error = new InvalidOperationException();

        var executeCalls = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.Setup(x => x.Execute(command))
            .Callback(() => executeCalls++)
            .Returns(new ExecutedResult(batch));

        var publishCalls = 0;
        var dispatcher = new Mock<IApplicationDispatcher<IMatchApplicationEvent>>(
            MockBehavior.Strict);
        dispatcher.Setup(x => x.PublishAsync(
                It.Is<NewMatchEventsBatchCreatedEvent>(e =>
                    e.MatchId == matchId && ReferenceEquals(e.Batch, batch)),
                token))
            .Callback(() => publishCalls++)
            .Returns(Task.FromException(error));

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            dispatcher.Object);

        // Act
        var execution = session.ExecuteAsync(command, token);
        var exception = await Record.ExceptionAsync(() => execution);

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        execution.Exception!.InnerException.Should().BeSameAs(error);
        executeCalls.Should().Be(1);
        publishCalls.Should().Be(1);
    }

    [Fact(DisplayName = "A cancelled publication cancels execution without retry.")]
    [Trait("Category", "Unit")]
    public async Task PropagatesPublicationCancellationWithoutRetryAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        var token = cancellation.Token;
        var matchId = new MatchId(Guid.NewGuid());
        var command = new TestCommand(matchId, PlayerId.System);
        var batch = new TestBatch(new(7));

        var executeCalls = 0;
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.Setup(x => x.Execute(command))
            .Callback(() => executeCalls++)
            .Returns(new ExecutedResult(batch));

        var publishCalls = 0;
        var dispatcher = new Mock<IApplicationDispatcher<IMatchApplicationEvent>>(
            MockBehavior.Strict);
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

        using var session = new MatchSession(
            match.Object,
            Mock.Of<IMatchContextAccessor<IRestorationContext>>(
                MockBehavior.Strict),
            dispatcher.Object);

        // Act
        var execution = session.ExecuteAsync(command, token);
        var exception = await Record.ExceptionAsync(() => execution);

        // Assert
        exception.Should().BeOfType<TaskCanceledException>();
        execution.IsCanceled.Should().BeTrue();
        executeCalls.Should().Be(1);
        publishCalls.Should().Be(1);
    }

    private sealed record TestCommand(MatchId MatchId, PlayerId Actor) : ICommand
    {
        public IMatchEvent YieldGameEvent() => throw new NotSupportedException();
    }

    private sealed record TestBatch(MatchVersion MatchVersion) : IMatchEventsBatch
    {
        public IReadOnlyList<IMatchEvent> Events { get; } = [];

        public IEnumerator<IMatchEvent> GetEnumerator() => Events.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
