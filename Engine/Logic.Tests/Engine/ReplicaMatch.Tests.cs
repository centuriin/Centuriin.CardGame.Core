using Centuriin.CardGame.Core.Engine.Logic.Commands;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Logic.Engine;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Engine.Results;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Engine;

public sealed class ReplicaMatchTests
{
    [Fact(DisplayName = "Exposes the replica identity and initial match state.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var typeId = new GameTypeId(1);

        var state = new MatchState(new TurnAutomat());

        // Act
        var match = new ReplicaMatch(
            matchId,
            typeId,
            state,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Assert
        match.Id.Should().Be(matchId);
        match.TypeId.Should().Be(typeId);
        match.State.Should().BeSameAs(state);
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Cannot create a replica match without match state.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutState()
    {
        // Act
        var exception = Record.Exception(() =>
            new ReplicaMatch(
                new(Guid.NewGuid()),
                new(1),
                state: null!,
                Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
                Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
                Mock.Of<ICommandValidator>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot create a replica match without an ID provider.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutEntityIdProvider()
    {
        // Act
        var exception = Record.Exception(() =>
            new ReplicaMatch(
                new(Guid.NewGuid()),
                new(1),
                Mock.Of<IMatchState>(MockBehavior.Strict),
                entityIdProvider: null!,
                Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
                Mock.Of<ICommandValidator>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot create a replica match without an event applier.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutEventApplier()
    {
        // Act
        var exception = Record.Exception(() =>
            new ReplicaMatch(
                new(Guid.NewGuid()),
                new(1),
                Mock.Of<IMatchState>(MockBehavior.Strict),
                Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
                eventApplier: null!,
                Mock.Of<ICommandValidator>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot create a replica match without a command validator.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutCommandValidator()
    {
        // Act
        var exception = Record.Exception(() =>
            new ReplicaMatch(
                new(Guid.NewGuid()),
                new(1),
                Mock.Of<IMatchState>(MockBehavior.Strict),
                Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
                Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
                commandValidator: null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Restores entities before restoring the identifier sequence.")]
    [Trait("Category", "Unit")]
    public void CanLoadSnapshotAndRestoreIdentifier()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var typeId = new GameTypeId(1);
        var card = new Card(new(2));
        var lastEntityId = new EntityId(42);
        var snapshot = new MatchSnapshot(
            matchId,
            typeId,
            MatchStatus.Running,
            new MatchVersion(3),
            lastEntityId,
            new TurnOrder([], [new(1)]),
            [card]);

        var state = new MatchState(new TurnAutomat());
        var entitiesAtIdentifierRestore = new List<EntityId[]>();
        var provider = new Mock<IEntityIdProvider>(MockBehavior.Strict);
        provider.Setup(x => x.SetInitialId(lastEntityId))
            .Callback(() => entitiesAtIdentifierRestore.Add(
                state.Entities.Select(entity => entity.Id).ToArray()));

        var match = new ReplicaMatch(
            matchId,
            typeId,
            state,
            provider.Object,
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        match.LoadSnapshot(snapshot);

        // Assert
        entitiesAtIdentifierRestore.Should().ContainSingle()
            .Which.Should().Equal(card.Id);
        match.State.Entities.Get<Card>(card.Id)
            .Should().NotBeSameAs(snapshot.Entities.Get<Card>(card.Id));
        match.State.Status.Should().Be(MatchStatus.Running);
        match.State.TurnAutomat.ActivePlayer.Should().Be(new EntityId(1));
        match.Version.Should().Be(new MatchVersion(3));
    }

    [Fact(DisplayName = "Stops restoring a snapshot when entity loading fails.")]
    [Trait("Category", "Unit")]
    public void CanPropagateEntityLoadingFailure()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var typeId = new GameTypeId(1);
        var snapshot = new MatchSnapshot(
            matchId,
            typeId,
            MatchStatus.Created,
            new MatchVersion(3),
            new EntityId(42),
            new TurnOrder([], []),
            [new Card(new(2))]);

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.SetupGet(x => x.IsEmpty)
            .Returns(true);
        entities.Setup(x => x.Add(It.IsAny<IEnumerable<EntityBase>>()))
            .Throws<NotSupportedException>();

        var turns = new TurnAutomat();
        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);
        state.SetupGet(x => x.TurnAutomat)
            .Returns(turns);
        state.Setup(x => x.ChangeStatus(MatchStatus.Created));

        var match = new ReplicaMatch(
            matchId,
            typeId,
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => match.LoadSnapshot(snapshot));

        // Assert
        exception.Should().BeOfType<NotSupportedException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Cannot load a null snapshot.")]
    [Trait("Category", "Unit")]
    public void CanNotLoadNullSnapshot()
    {
        // Arrange
        var match = CreateMatch(
            new(Guid.NewGuid()),
            new(1),
            Mock.Of<IMatchState>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => match.LoadSnapshot(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Theory(DisplayName = "Rejects a snapshot for a different match or game type.")]
    [InlineData("00000000-0000-0000-0000-000000000002", 1)]
    [InlineData("00000000-0000-0000-0000-000000000001", 2)]
    [Trait("Category", "Unit")]
    public void CanNotLoadSnapshotWithDifferentIdentity(string snapshotId, int typeId)
    {
        // Arrange
        var matchId = new MatchId(Guid.Parse("00000000-0000-0000-0000-000000000001"));
        var snapshot = new MatchSnapshot(
            new(Guid.Parse(snapshotId)),
            new(typeId),
            MatchStatus.Running,
            new(3),
            new(42),
            new TurnOrder([], [new(1)]),
            [new Card(new(2))]);

        var state = new MatchState(new TurnAutomat());

        var match = CreateMatch(matchId, new(1), state);

        // Act
        var exception = Record.Exception(() => match.LoadSnapshot(snapshot));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        state.Status.Should().Be(MatchStatus.Created);
        state.Entities.Should().BeEmpty();
        state.TurnAutomat.GetEnumerable().Should().BeEmpty();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Theory(DisplayName = "Rejects a snapshot after the match leaves the created state.")]
    [InlineData(MatchStatus.Running)]
    [InlineData(MatchStatus.Finished)]
    [InlineData(MatchStatus.Aborted)]
    [Trait("Category", "Unit")]
    public void CanNotLoadSnapshotOutsideCreatedState(MatchStatus status)
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var typeId = new GameTypeId(1);
        var snapshot = new MatchSnapshot(
            matchId,
            typeId,
            MatchStatus.Created,
            new(3),
            new(42),
            new TurnOrder([], [new(1)]),
            [new Card(new(2))]);

        var state = new MatchState(new TurnAutomat());
        state.ChangeStatus(status);

        var match = CreateMatch(matchId, typeId, state);

        // Act
        var exception = Record.Exception(() => match.LoadSnapshot(snapshot));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        state.Status.Should().Be(status);
        state.Entities.Should().BeEmpty();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Rejects a snapshot when the match already contains entities.")]
    [Trait("Category", "Unit")]
    public void CanNotLoadSnapshotIntoPopulatedState()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var typeId = new GameTypeId(1);
        var card = new Card(new(2));
        var snapshot = new MatchSnapshot(
            matchId,
            typeId,
            MatchStatus.Running,
            new(3),
            new(42),
            new TurnOrder([], [new(1)]),
            [new Card(new(3))]);

        var state = new MatchState(new TurnAutomat());
        state.Entities.Add(card);

        var match = CreateMatch(matchId, typeId, state);

        // Act
        var exception = Record.Exception(() => match.LoadSnapshot(snapshot));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        state.Status.Should().Be(MatchStatus.Created);
        state.Entities.Should().ContainSingle().Which.Should().BeSameAs(card);
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Theory(DisplayName = "Rejects a snapshot whose turn order is incomplete.")]
    [MemberData(nameof(IncompleteTurnOrders))]
    [Trait("Category", "Unit")]
    public void CanNotLoadSnapshotWithIncompleteTurns(TurnOrder? turns)
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var typeId = new GameTypeId(1);

        var snapshot = new Mock<IMatchSnapshot>(MockBehavior.Strict);
        snapshot.SetupGet(x => x.MatchId)
            .Returns(matchId);
        snapshot.SetupGet(x => x.TypeId)
            .Returns(typeId);
        snapshot.SetupGet(x => x.Turns)
            .Returns(turns!);

        var state = new MatchState(new TurnAutomat());

        var match = CreateMatch(matchId, typeId, state);

        // Act
        var exception = Record.Exception(() => match.LoadSnapshot(snapshot.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        state.Status.Should().Be(MatchStatus.Created);
        state.Entities.Should().BeEmpty();
        state.TurnAutomat.GetEnumerable().Should().BeEmpty();
        match.Version.Should().Be(MatchVersion.Default);
    }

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
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var result = match.Start();

        // Assert
        result.Should().BeOfType<PreparedResult>()
            .Which.MatchVersion.Should().Be(MatchVersion.Default);
        statusChangeCalls.Should().Be(1);
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Prepares without yielding or applying events.")]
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
        validator.Setup(x => x.Validate(command.Object))
            .Callback(() => validationCalls++)
            .Returns(CommandValidationResult.Passed);

        var match = new ReplicaMatch(
            matchId,
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            validator.Object);

        // Act
        var result = match.Execute(command.Object);

        // Assert
        result.Should().BeOfType<PreparedResult>()
            .Which.MatchVersion.Should().Be(MatchVersion.Default);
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
        validator.Setup(x => x.Validate(command.Object))
            .Callback(() => validationCalls++)
            .Returns(CommandValidationResult.Rejected(1207));

        var match = new ReplicaMatch(
            matchId,
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            validator.Object);

        var version = new MatchVersion(1);
        match.Apply(new MatchEventsBatch(version, []));

        // Act
        var result = match.Execute(command.Object);

        // Assert
        var rejected = result.Should().BeOfType<RejectedResult>().Which;
        rejected.StatusCode.Should().Be(1207);
        rejected.MatchVersion.Should().Be(version);
        match.Version.Should().Be(version);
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
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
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
            new GameTypeId(1),
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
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
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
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
            new GameTypeId(1),
            new MatchState(new TurnAutomat()),
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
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
            new GameTypeId(1),
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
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
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Apply(batch));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Theory(DisplayName = "Rejects commands before validation unless running.")]
    [InlineData(MatchStatus.Created, CommandReason.MATCH_NOT_STARTED)]
    [InlineData(MatchStatus.Finished, CommandReason.MATCH_FINISHED)]
    [InlineData(MatchStatus.Aborted, CommandReason.MATCH_ABORTED)]
    [Trait("Category", "Unit")]
    public void CanNotExecuteOutsideRunningState(MatchStatus status, int statusCode)
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var version = new MatchVersion(1);

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.MatchId)
            .Returns(matchId);

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Running);

        var match = new ReplicaMatch(
            matchId,
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));
        match.Apply(new MatchEventsBatch(version, []));

        state.SetupGet(x => x.Status)
            .Returns(status);

        // Act
        var result = match.Execute(command.Object);

        // Assert
        var rejected = result.Should().BeOfType<RejectedResult>().Which;
        rejected.StatusCode.Should().Be(statusCode);
        rejected.MatchVersion.Should().Be(version);
        match.Version.Should().Be(version);
    }

    [Theory(DisplayName = "Rejects unsupported match states with an exception.")]
    [InlineData(MatchStatus.None)]
    [InlineData((MatchStatus)123)]
    [Trait("Category", "Unit")]
    public void CanNotExecuteWithUnsupportedState(MatchStatus status)
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.MatchId)
            .Returns(matchId);

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(status);

        var match = new ReplicaMatch(
            matchId,
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => match.Execute(command.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Checks match identity before the match state.")]
    [Trait("Category", "Unit")]
    public void CanNotExecuteForeignCommand()
    {
        // Arrange
        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.MatchId)
            .Returns(new MatchId(Guid.NewGuid()));

        var match = new ReplicaMatch(
            new(Guid.NewGuid()),
            new GameTypeId(1),
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => match.Execute(command.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Checks for a null command before the match state.")]
    [Trait("Category", "Unit")]
    public void CanNotExecuteNullCommand()
    {
        // Arrange
        var match = new ReplicaMatch(
            new(Guid.NewGuid()),
            new GameTypeId(1),
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => match.Execute(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
        match.Version.Should().Be(MatchVersion.Default);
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
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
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

    public static TheoryData<TurnOrder?> IncompleteTurnOrders => new()
    {
        (TurnOrder?)null,
        new TurnOrder(default, []),
        new TurnOrder([], default)
    };

    private static ReplicaMatch CreateMatch(
        MatchId matchId,
        GameTypeId typeId,
        IMatchState state) =>
        new(
            matchId,
            typeId,
            state,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));
}
