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

        var state = Mock.Of<IMatchState>(MockBehavior.Strict);

        // Act
        var match = new ReplicaMatch(
            matchId,
            state,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Assert
        match.Id.Should().Be(matchId);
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
        var card = new Card(new(2));
        var lastEntityId = new EntityId(42);
        var snapshot = new MatchSnapshot(
            matchId,
            MatchStatus.Running,
            new MatchVersion(3),
            lastEntityId,
            new TurnOrder([], [new(1)]),
            [card]);

        var calls = new List<string>();
        var loaded = new List<EntityBase>();
        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.SetupGet(x => x.IsEmpty)
            .Returns(true);
        entities.Setup(x => x.Add(It.IsAny<IEnumerable<EntityBase>>()))
            .Callback<IEnumerable<EntityBase>>(items =>
            {
                loaded.AddRange(items);
                calls.Add("entities");
            });

        var turns = new Mock<ITurnAutomat>(MockBehavior.Strict);
        turns.Setup(x => x.Restore(snapshot.Turns))
            .Callback(() => calls.Add("turns"));

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);
        state.SetupGet(x => x.TurnAutomat)
            .Returns(turns.Object);
        state.Setup(x => x.ChangeStatus(snapshot.GameStatus))
            .Callback(() => calls.Add("status"));

        var provider = new Mock<IEntityIdProvider>(MockBehavior.Strict);
        provider.Setup(x => x.SetInitialId(lastEntityId))
            .Callback(() => calls.Add("identifier"));

        var match = new ReplicaMatch(
            matchId,
            state.Object,
            provider.Object,
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        match.LoadSnapshot(snapshot);

        // Assert
        calls.Should().Equal("status", "turns", "entities", "identifier");
        loaded.Should().ContainSingle().Which.Should().BeEquivalentTo(card);
        loaded.Single().Should().NotBeSameAs(snapshot.Entities.Get<Card>(card.Id));
        match.Version.Should().Be(new MatchVersion(3));
    }

    [Fact(DisplayName = "Stops restoring a snapshot when entity loading fails.")]
    [Trait("Category", "Unit")]
    public void CanPropagateEntityLoadingFailure()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var snapshot = new MatchSnapshot(
            matchId,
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

        var turns = new Mock<ITurnAutomat>(MockBehavior.Strict);
        turns.Setup(x => x.Restore(snapshot.Turns));

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);
        state.SetupGet(x => x.TurnAutomat)
            .Returns(turns.Object);
        state.Setup(x => x.ChangeStatus(MatchStatus.Created));

        var match = new ReplicaMatch(
            matchId,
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

    [Fact(DisplayName = "Wraps a snapshot restore failure without adopting its version.")]
    [Trait("Category", "Unit")]
    public void WrapsSnapshotRestoreFailure()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var turns = new TurnOrder([], []);
        var snapshot = new MatchSnapshot(
            matchId,
            MatchStatus.Running,
            new(3),
            new(42),
            turns,
            []);

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.SetupGet(x => x.IsEmpty)
            .Returns(true);

        var automat = new Mock<ITurnAutomat>(MockBehavior.Strict);
        automat.Setup(x => x.Restore(turns))
            .Throws<InvalidOperationException>();

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);
        state.SetupGet(x => x.TurnAutomat)
            .Returns(automat.Object);
        state.Setup(x => x.ChangeStatus(MatchStatus.Running));

        var match = CreateMatch(matchId, state.Object);

        // Act
        var exception = Record.Exception(() => match.LoadSnapshot(snapshot));
        var cause = exception?.InnerException;

        // Assert
        exception.Should().BeOfType<EngineException>();
        cause.Should().BeOfType<InvalidOperationException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Cannot load a null snapshot.")]
    [Trait("Category", "Unit")]
    public void CanNotLoadNullSnapshot()
    {
        // Arrange
        var match = CreateMatch(
            new(Guid.NewGuid()),
            Mock.Of<IMatchState>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => match.LoadSnapshot(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Rejects a snapshot for a different match.")]
    [Trait("Category", "Unit")]
    public void CanNotLoadSnapshotForDifferentMatch()
    {
        // Arrange
        var snapshot = new MatchSnapshot(
            new(Guid.NewGuid()),
            MatchStatus.Running,
            new(3),
            new(42),
            new TurnOrder([], [new(1)]),
            [new Card(new(2))]);

        var match = CreateMatch(
            new(Guid.NewGuid()),
            Mock.Of<IMatchState>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => match.LoadSnapshot(snapshot));

        // Assert
        exception.Should().BeOfType<EngineException>();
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
        var snapshot = new MatchSnapshot(
            matchId,
            MatchStatus.Created,
            new(3),
            new(42),
            new TurnOrder([], [new(1)]),
            [new Card(new(2))]);

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(status);

        var match = CreateMatch(matchId, state.Object);

        // Act
        var exception = Record.Exception(() => match.LoadSnapshot(snapshot));

        // Assert
        exception.Should().BeOfType<EngineException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Rejects a snapshot when the match already contains entities.")]
    [Trait("Category", "Unit")]
    public void CanNotLoadSnapshotIntoPopulatedState()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var snapshot = new MatchSnapshot(
            matchId,
            MatchStatus.Running,
            new(3),
            new(42),
            new TurnOrder([], [new(1)]),
            [new Card(new(3))]);

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.SetupGet(x => x.IsEmpty)
            .Returns(false);

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var match = CreateMatch(matchId, state.Object);

        // Act
        var exception = Record.Exception(() => match.LoadSnapshot(snapshot));

        // Assert
        exception.Should().BeOfType<EngineException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Theory(DisplayName = "Rejects a snapshot whose turn order is incomplete.")]
    [MemberData(nameof(IncompleteTurnOrders))]
    [Trait("Category", "Unit")]
    public void CanNotLoadSnapshotWithIncompleteTurns(TurnOrder? turns)
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var snapshot = new Mock<IMatchSnapshot>(MockBehavior.Strict);
        snapshot.SetupGet(x => x.MatchId)
            .Returns(matchId);
        snapshot.SetupGet(x => x.Turns)
            .Returns(turns!);

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.SetupGet(x => x.IsEmpty)
            .Returns(true);

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var match = CreateMatch(matchId, state.Object);

        // Act
        var exception = Record.Exception(() => match.LoadSnapshot(snapshot.Object));

        // Assert
        exception.Should().BeOfType<EngineException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Starts a replica without events or a version change.")]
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

        var started = new MatchStartedEvent(matchId);

        var applier = new Mock<IMatchEventApplier>(MockBehavior.Strict);
        applier.Setup(x => x.Apply(started));

        var match = new ReplicaMatch(
            matchId,
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            applier.Object,
            validator.Object);

        var version = new MatchVersion(1);
        match.Apply(new BatchesCollection([new MatchEventsBatch(version, [started])]));

        // Act
        var result = match.Execute(command.Object);

        // Assert
        var rejected = result.Should().BeOfType<RejectedResult>().Which;
        rejected.StatusCode.Should().Be(1207);
        rejected.MatchVersion.Should().Be(version);
        match.Version.Should().Be(version);
        validationCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Applies consecutive batches in order and advances the version.")]
    [Trait("Category", "Unit")]
    public void CanApplyConsecutiveBatches()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        IMatchEvent[] firstEvents =
        [
            new MatchStartedEvent(matchId),
            new TurnStartedEvent(matchId, new(1))
        ];

        IMatchEvent[] secondEvents = [new TurnEndedEvent(matchId, new(1))];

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
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            applier.Object,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        match.Apply(new BatchesCollection(
            [
                new MatchEventsBatch(new(1), firstEvents),
                new MatchEventsBatch(new(2), secondEvents)
            ]));

        // Assert
        applied.Should().Equal(firstEvents.Concat(secondEvents));
        match.Version.Should().Be(new MatchVersion(2));
    }

    [Theory(DisplayName = "Rejects a batch with an unexpected version.")]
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
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Apply(new BatchesCollection([batch])));

        // Assert
        exception.Should().BeOfType<EngineException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Cannot apply the same collection twice.")]
    [Trait("Category", "Unit")]
    public void CanNotApplySameCollectionTwice()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var started = new MatchStartedEvent(matchId);
        var batches = new BatchesCollection([new MatchEventsBatch(new(1), [started])]);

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
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            applier.Object,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));
        match.Apply(batches);

        // Act
        var exception = Record.Exception(() => match.Apply(batches));

        // Assert
        exception.Should().BeOfType<EngineException>();
        appliedCalls.Should().Be(1);
        match.Version.Should().Be(new MatchVersion(1));
    }

    [Fact(DisplayName = "Rejects a foreign event in a start batch.")]
    [Trait("Category", "Unit")]
    public void CanNotApplyBatchWithForeignEvent()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var batch = new MatchEventsBatch(
            new MatchVersion(1),
            [
                new MatchStartedEvent(matchId),
                new TurnStartedEvent(new(Guid.NewGuid()), new(1))
            ]);

        var match = new ReplicaMatch(
            matchId,
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Apply(new BatchesCollection([batch])));

        // Assert
        exception.Should().BeOfType<EngineException>();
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
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => match.Apply(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Rejects a non-start first event before reading state.")]
    [Trait("Category", "Unit")]
    public void CanNotApplyHistoryWithDifferentFirstEvent()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var match = CreateMatch(
            matchId,
            Mock.Of<IMatchState>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => match.Apply(new BatchesCollection(
            [new MatchEventsBatch(new(1), [new TurnStartedEvent(matchId, new(1))])])));

        // Assert
        exception.Should().BeOfType<EngineException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Applies the recorded start after preparing a replica locally.")]
    [Trait("Category", "Unit")]
    public void CanApplyRecordedStartAfterLocalStart()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var started = new MatchStartedEvent(matchId);
        var batch = new MatchEventsBatch(new(1), [started]);
        var status = MatchStatus.Created;

        var statusChangeCalls = 0;
        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(() => status);
        state.Setup(x => x.ChangeStatus(MatchStatus.Running))
            .Callback(() =>
            {
                statusChangeCalls++;
                status = MatchStatus.Running;
            });

        var appliedCalls = 0;
        var applier = new Mock<IMatchEventApplier>(MockBehavior.Strict);
        applier.Setup(x => x.Apply(started))
            .Callback(() => appliedCalls++);

        var match = new ReplicaMatch(
            matchId,
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            applier.Object,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));
        match.Start();

        // Act
        match.Apply(new BatchesCollection([batch]));

        // Assert
        appliedCalls.Should().Be(1);
        statusChangeCalls.Should().Be(1);
        match.State.Status.Should().Be(MatchStatus.Running);
        match.Version.Should().Be(batch.MatchVersion);
    }

    [Fact(DisplayName = "Keeps a created match unchanged for an empty history.")]
    [Trait("Category", "Unit")]
    public void CanApplyEmptyHistory()
    {
        // Arrange
        var match = CreateMatch(
            new(Guid.NewGuid()),
            Mock.Of<IMatchState>(MockBehavior.Strict));

        // Act
        match.Apply(new BatchesCollection([]));

        // Assert
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Applies versions 101 to 103 after loading version 100.")]
    [Trait("Category", "Unit")]
    public void CanApplyHistoryAfterSnapshotVersion()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var snapshot = new MatchSnapshot(
            matchId,
            MatchStatus.Running,
            new(100),
            new(5),
            new TurnOrder([new(1), new(2)], [new(2)]),
            []);
        var first = new TurnStartedEvent(matchId, new(2));
        var last = new TurnEndedEvent(matchId, new(2));
        var batches = new BatchesCollection(
            [
                new MatchEventsBatch(new(101), [first]),
                new MatchEventsBatch(new(102), []),
                new MatchEventsBatch(new(103), [last])
            ]);

        var applied = new List<IMatchEvent>();
        var applier = new Mock<IMatchEventApplier>(MockBehavior.Strict);
        applier.Setup(x => x.Apply(first))
            .Callback(() => applied.Add(first));
        applier.Setup(x => x.Apply(last))
            .Callback(() => applied.Add(last));

        var match = CreateRestoredMatch(snapshot, out var state, applier.Object);
        state.SetupGet(x => x.Status)
            .Returns(snapshot.GameStatus);

        // Act
        match.Apply(batches);

        // Assert
        applied.Should().Equal(first, last);
        match.Version.Should().Be(new MatchVersion(103));
    }

    [Theory(DisplayName = "Rejects histories that start at the wrong version.")]
    [InlineData(100, 101)]
    [InlineData(102)]
    [InlineData(100, 101, 102, 103)]
    [InlineData(98, 99, 100)]
    [Trait("Category", "Unit")]
    public void CanNotApplyHistoryWithWrongBoundary(params int[] versions)
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var snapshot = new MatchSnapshot(
            matchId,
            MatchStatus.Running,
            new(100),
            new(5),
            new TurnOrder([new(1), new(2)], [new(2)]),
            []);

        var match = CreateRestoredMatch(
            snapshot,
            out _,
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict));

        var batches = new BatchesCollection(
            versions
                .Select(version => new MatchEventsBatch(
                    new(version),
                    [new TurnStartedEvent(matchId, new(2))]))
                .ToArray());

        // Act
        var exception = Record.Exception(() => match.Apply(batches));

        // Assert
        exception.Should().BeOfType<EngineException>();
        match.Version.Should().Be(snapshot.Version);
    }

    [Fact(DisplayName = "Rejects a foreign event in version 103 before any apply.")]
    [Trait("Category", "Unit")]
    public void CanNotApplyHistoryWithForeignEventInLastBatch()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var player = new EntityId(2);
        var card = new Card(new(5));
        var snapshot = new MatchSnapshot(
            matchId,
            MatchStatus.Running,
            new(100),
            card.Id,
            new TurnOrder([new(1), player], [player]),
            [card]);

        var match = CreateRestoredMatch(
            snapshot,
            out _,
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict));

        var batches = new BatchesCollection(
            [
                new MatchEventsBatch(new(101), [new TurnStartedEvent(matchId, player)]),
                new MatchEventsBatch(new(102), [new TurnEndedEvent(matchId, player)]),
                new MatchEventsBatch(
                    new(103),
                    [
                        new TurnStartedEvent(matchId, new(1)),
                        new TurnEndedEvent(new(Guid.NewGuid()), new(1))
                    ])
            ]);

        // Act
        var exception = Record.Exception(() => match.Apply(batches));

        // Assert
        exception.Should().BeOfType<EngineException>();
        match.Version.Should().Be(snapshot.Version);
    }

    [Fact(DisplayName = "Rejects a collection already applied to a different match.")]
    [Trait("Category", "Unit")]
    public void CanNotReuseHistoryOnDifferentMatch()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var started = new MatchStartedEvent(matchId);
        var batches = new BatchesCollection([new MatchEventsBatch(new(1), [started])]);

        var applier = new Mock<IMatchEventApplier>(MockBehavior.Strict);
        applier.Setup(x => x.Apply(started));

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Running);

        var source = new ReplicaMatch(
            matchId,
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            applier.Object,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));
        source.Apply(batches);

        var target = CreateMatch(
            new(Guid.NewGuid()),
            Mock.Of<IMatchState>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => target.Apply(batches));

        // Assert
        exception.Should().BeOfType<EngineException>();
        target.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Rejects an empty first batch before reading state.")]
    [Trait("Category", "Unit")]
    public void CanNotApplyHistoryWithEmptyFirstBatch()
    {
        // Arrange
        var match = CreateMatch(
            new(Guid.NewGuid()),
            Mock.Of<IMatchState>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Apply(new BatchesCollection([new MatchEventsBatch(new(1), [])])));

        // Assert
        exception.Should().BeOfType<EngineException>();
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

        var started = new MatchStartedEvent(matchId);

        var applier = new Mock<IMatchEventApplier>(MockBehavior.Strict);
        applier.Setup(x => x.Apply(started));

        var match = new ReplicaMatch(
            matchId,
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            applier.Object,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));
        match.Apply(new BatchesCollection([new MatchEventsBatch(version, [started])]));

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
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => match.Execute(command.Object));

        // Assert
        exception.Should().BeOfType<EngineException>();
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
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => match.Execute(command.Object));

        // Assert
        exception.Should().BeOfType<EngineException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Checks for a null command before the match state.")]
    [Trait("Category", "Unit")]
    public void CanNotExecuteNullCommand()
    {
        // Arrange
        var match = new ReplicaMatch(
            new(Guid.NewGuid()),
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

    [Fact(DisplayName = "Keeps the last fully applied batch version on replay failure.")]
    [Trait("Category", "Unit")]
    public void CanPropagateEventApplicationFailure()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var first = new MatchStartedEvent(matchId);
        var second = new TurnStartedEvent(matchId, new(1));
        var third = new TurnEndedEvent(matchId, new(1));

        var firstBatch = new MatchEventsBatch(new(1), [first]);
        var secondBatch = new MatchEventsBatch(
            new(2),
            [second, third, new TurnStartedEvent(matchId, new(2))]);

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Running);

        var applied = new List<IMatchEvent>();
        var applier = new Mock<IMatchEventApplier>(MockBehavior.Strict);
        applier.Setup(x => x.Apply(first))
            .Callback(() => applied.Add(first));
        applier.Setup(x => x.Apply(second))
            .Callback(() => applied.Add(second));
        applier.Setup(x => x.Apply(third))
            .Callback(() => applied.Add(third))
            .Throws<InvalidOperationException>();

        var match = new ReplicaMatch(
            matchId,
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            applier.Object,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Apply(new BatchesCollection([firstBatch, secondBatch])));
        var cause = exception?.InnerException;

        // Assert
        exception.Should().BeOfType<EngineException>();
        cause.Should().BeOfType<InvalidOperationException>();
        applied.Should().Equal(first, second, third);
        match.Version.Should().Be(new MatchVersion(1));
    }

    public static TheoryData<TurnOrder?> IncompleteTurnOrders => new()
    {
        (TurnOrder?)null,
        new TurnOrder(default, []),
        new TurnOrder([], default)
    };

    private static ReplicaMatch CreateRestoredMatch(
        IMatchSnapshot snapshot,
        out Mock<IMatchState> state,
        IMatchEventApplier applier)
    {
        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.SetupGet(x => x.IsEmpty)
            .Returns(true);
        entities.Setup(x => x.Add(It.IsAny<IEnumerable<EntityBase>>()));

        var turns = new Mock<ITurnAutomat>(MockBehavior.Strict);
        turns.Setup(x => x.Restore(snapshot.Turns));

        state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);
        state.SetupGet(x => x.TurnAutomat)
            .Returns(turns.Object);
        state.Setup(x => x.ChangeStatus(snapshot.GameStatus));

        var provider = new Mock<IEntityIdProvider>(MockBehavior.Strict);
        provider.Setup(x => x.SetInitialId(snapshot.LastEntityId));

        var match = new ReplicaMatch(
            snapshot.MatchId,
            state.Object,
            provider.Object,
            applier,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));
        match.LoadSnapshot(snapshot);
        state.Reset();

        return match;
    }

    private static ReplicaMatch CreateMatch(
        MatchId matchId,
        IMatchState state) =>
        new(
            matchId,
            state,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));
}
