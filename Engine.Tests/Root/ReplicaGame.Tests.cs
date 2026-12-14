using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root;
using Centuriin.CardGame.Core.Engine.Root.State;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Tests.Root;

public sealed class ReplicaGameTests
{
    [Fact(DisplayName = "Can start a replica without applying events or advancing its version.")]
    [Trait("Category", "Unit")]
    public void CanStartReplica()
    {
        // Arrange
        var statusChangeCalls = 0;
        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);
        state.Setup(x => x.ChangeStatus(MatchStatus.Running))
            .Callback(() => statusChangeCalls++);

        var match = new ReplicaMatch(
            new(Guid.NewGuid()),
            state.Object,
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var result = match.Start();

        // Assert
        result.Should().BeOfType<PreparedResult>().Which.MatchVersion.Should().Be(MatchVersion.Default);
        statusChangeCalls.Should().Be(1);
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Can prepare a valid command without yielding or applying its domain event.")]
    [Trait("Category", "Unit")]
    public void CanPrepareCommand()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Running);

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.MatchId)
            .Returns(matchId);

        var validationCalls = 0;
        var validator = new Mock<ICommandValidator>(MockBehavior.Strict);
        validator.Setup(x => x.IsValid(command.Object))
            .Callback(() => validationCalls++)
            .Returns(true);

        var match = new ReplicaMatch(
            matchId,
            state.Object,
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            validator.Object);

        // Act
        var result = match.Execute(command.Object);

        // Assert
        result.Should().BeOfType<PreparedResult>().Which.MatchVersion.Should().Be(MatchVersion.Default);
        match.Version.Should().Be(MatchVersion.Default);
        validationCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Can reject a command on a replica without applying it.")]
    [Trait("Category", "Unit")]
    public void CanRejectCommand()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Running);

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.MatchId)
            .Returns(matchId);

        var validationCalls = 0;
        var validator = new Mock<ICommandValidator>(MockBehavior.Strict);
        validator.Setup(x => x.IsValid(command.Object))
            .Callback(() => validationCalls++)
            .Returns(false);

        var match = new ReplicaMatch(
            matchId,
            state.Object,
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            validator.Object);

        // Act
        var result = match.Execute(command.Object);

        // Assert
        result.Should().BeOfType<RejectedResult>().Which.MatchVersion.Should().Be(MatchVersion.Default);
        validationCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Can apply consecutive event batches in order and update the match version.")]
    [Trait("Category", "Unit")]
    public void CanApplyConsecutiveBatches()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        IMatchEvent[] firstEvents = [new MatchStartedEvent(matchId), new TurnStartedEvent(matchId, new(1))];
        var firstBatch = new MatchEventsBatch(new MatchVersion(1), firstEvents);

        IMatchEvent[] secondEvents = [new TurnEndedEvent(matchId, new(1))];
        var secondBatch = new MatchEventsBatch(new MatchVersion(2), secondEvents);

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Running);

        var applied = new List<IMatchEvent>();
        var applier = new Mock<IMatchEventApplier>(MockBehavior.Strict);
        applier.Setup(x => x.Apply(It.IsAny<IMatchEvent>()))
            .Callback<IMatchEvent>(applied.Add);

        var match = new ReplicaMatch(
            matchId,
            state.Object,
            applier.Object,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        match.Apply(firstBatch);
        match.Apply(secondBatch);

        // Assert
        applied.Should().Equal(firstEvents.Concat(secondEvents));
        match.Version.Should().Be(new MatchVersion(2));
    }

    [Theory(DisplayName = "Cannot apply a batch whose version is not the next match version.")]
    [InlineData(0)]
    [InlineData(2)]
    [Trait("Category", "Unit")]
    public void CanNotApplyUnexpectedVersion(int version)
    {
        // Arrange
        var batch = new MatchEventsBatch(new MatchVersion(version), []);

        var match = new ReplicaMatch(
            new(Guid.NewGuid()),
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Apply(batch));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Cannot apply the same event batch twice.")]
    [Trait("Category", "Unit")]
    public void CanNotApplyDuplicateBatch()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var started = new MatchStartedEvent(matchId);
        var batch = new MatchEventsBatch(new MatchVersion(1), [started]);

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Running);

        var appliedCalls = 0;
        var applier = new Mock<IMatchEventApplier>(MockBehavior.Strict);
        applier.Setup(x => x.Apply(started))
            .Callback(() => appliedCalls++);

        var match = new ReplicaMatch(
            matchId,
            state.Object,
            applier.Object,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));
        match.Apply(batch);

        // Act
        var exception = Record.Exception(() =>
            match.Apply(batch));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        appliedCalls.Should().Be(1);
        match.Version.Should().Be(new MatchVersion(1));
    }

    [Fact(DisplayName = "Cannot apply a start batch containing an event for another match.")]
    [Trait("Category", "Unit")]
    public void CanNotApplyBatchWithForeignEvent()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var foreignId = new MatchId(Guid.NewGuid());

        var batch = new MatchEventsBatch(
            new MatchVersion(1),
            [new MatchStartedEvent(matchId), new TurnStartedEvent(foreignId, new(1))]);

        var match = new ReplicaMatch(
            matchId,
            new MatchState(new TurnAutomat()),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Apply(batch));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        match.State.Status.Should().Be(MatchStatus.Created);
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Cannot apply a null event batch.")]
    [Trait("Category", "Unit")]
    public void CanNotApplyNullBatch()
    {
        // Arrange
        var match = new ReplicaMatch(
            new(Guid.NewGuid()),
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Apply(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot apply a regular event batch before a replica has started.")]
    [Trait("Category", "Unit")]
    public void CanNotApplyBeforeStart()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var batch = new MatchEventsBatch(
            new MatchVersion(1),
            [new TurnStartedEvent(matchId, new(1))]);

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);

        var match = new ReplicaMatch(
            matchId,
            state.Object,
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Apply(batch));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Cannot execute a command intended for another match.")]
    [Trait("Category", "Unit")]
    public void CanNotExecuteForeignCommand()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var foreignId = new MatchId(Guid.NewGuid());

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.MatchId)
            .Returns(foreignId);

        var match = new ReplicaMatch(
            matchId,
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Execute(command.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Cannot execute a null command.")]
    [Trait("Category", "Unit")]
    public void CanNotExecuteNullCommand()
    {
        // Arrange
        var match = new ReplicaMatch(
            new(Guid.NewGuid()),
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Execute(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Theory(DisplayName = "Cannot execute commands outside the running match state.")]
    [InlineData(MatchStatus.Created)]
    [InlineData(MatchStatus.Finished)]
    [InlineData(MatchStatus.Aborted)]
    [Trait("Category", "Unit")]
    public void CanNotExecuteOutsideRunningState(MatchStatus status)
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(status);

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.MatchId)
            .Returns(matchId);

        var match = new ReplicaMatch(
            matchId,
            state.Object,
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Execute(command.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Can stop batch application on failure without advancing the batch version.")]
    [Trait("Category", "Unit")]
    public void CanPropagateEventApplicationFailure()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var first = new MatchStartedEvent(matchId);

        var second = new TurnStartedEvent(matchId, new(1));

        IMatchEvent[] events = [first, second, new TurnEndedEvent(matchId, new(1))];
        var batch = new MatchEventsBatch(new MatchVersion(1), events);

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Running);

        var applied = new List<IMatchEvent>();
        var applier = new Mock<IMatchEventApplier>(MockBehavior.Strict);
        applier.Setup(x => x.Apply(first))
            .Callback(() => applied.Add(first));
        applier.Setup(x => x.Apply(second))
            .Callback(() => applied.Add(second))
            .Throws<InvalidOperationException>();

        var match = new ReplicaMatch(
            matchId,
            state.Object,
            applier.Object,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Apply(batch));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        applied.Should().Equal(first, second);
        match.Version.Should().Be(MatchVersion.Default);
    }
}