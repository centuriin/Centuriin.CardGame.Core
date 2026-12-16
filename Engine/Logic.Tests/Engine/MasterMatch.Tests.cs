using Centuriin.CardGame.Core.Engine.Logic.Commands;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Logic.Engine;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.Engine.Results;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Engine;

public sealed class MasterMatchTests
{
    [Fact(DisplayName = "Can be created with the supplied identity and match state.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var typeId = new GameTypeId(1);

        var state = Mock.Of<IMatchState>(MockBehavior.Strict);

        // Act
        var match = new MasterMatch(
            matchId,
            typeId,
            state,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<IMatchEventProducer>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Assert
        match.Id.Should().Be(matchId);
        match.TypeId.Should().Be(typeId);
        match.State.Should().BeSameAs(state);
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Cannot create a master match without match state.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutState()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatch(
                new(Guid.NewGuid()),
                new(1),
                state: null!,
                Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
                Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
                Mock.Of<IMatchEventProducer>(MockBehavior.Strict),
                Mock.Of<ICommandValidator>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot create a master match without an ID provider.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutEntityIdProvider()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatch(
                new(Guid.NewGuid()),
                new(1),
                Mock.Of<IMatchState>(MockBehavior.Strict),
                entityIdProvider: null!,
                Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
                Mock.Of<IMatchEventProducer>(MockBehavior.Strict),
                Mock.Of<ICommandValidator>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot create a master match without an event applier.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutEventApplier()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatch(
                new(Guid.NewGuid()),
                new(1),
                Mock.Of<IMatchState>(MockBehavior.Strict),
                Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
                eventApplier: null!,
                Mock.Of<IMatchEventProducer>(MockBehavior.Strict),
                Mock.Of<ICommandValidator>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without an event producer.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutEventProducer()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatch(
                new(Guid.NewGuid()),
                new GameTypeId(1),
                Mock.Of<IMatchState>(MockBehavior.Strict),
                Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
                Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
                eventProducer: null!,
                Mock.Of<ICommandValidator>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot create a master match without a command validator.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutCommandValidator()
    {
        // Act
        var exception = Record.Exception(() =>
            new MasterMatch(
                new(Guid.NewGuid()),
                new(1),
                Mock.Of<IMatchState>(MockBehavior.Strict),
                Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
                Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
                Mock.Of<IMatchEventProducer>(MockBehavior.Strict),
                commandValidator: null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Captures the current match version, turn order, and entities.")]
    [Trait("Category", "Unit")]
    public void CanCaptureSnapshot()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var typeId = new GameTypeId(4);
        var owner = new OwnerComponent(new(1));
        var card = new Card(new(8), [owner]);
        var lastEntityId = new EntityId(21);
        var turns = new TurnOrder([new(1), new(2)], [new(2)]);

        var state = new MatchState(new TurnAutomat());
        state.Entities.Add(card);
        state.TurnAutomat.Restore(turns);

        var entityIds = new EntityIdProvider();
        entityIds.SetInitialId(lastEntityId);

        var producer = new Mock<IMatchEventProducer>(MockBehavior.Strict);
        producer.Setup(x => x.Produce(It.IsAny<MatchStartedEvent>()))
            .Returns([new MatchStartedEvent(matchId)]);

        var match = new MasterMatch(
            matchId,
            typeId,
            state,
            entityIds,
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            producer.Object,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));
        match.Start();

        // Act
        var snapshot = match.GetSnapshot();

        // Assert
        snapshot.Should().BeEquivalentTo(new
        {
            MatchId = matchId,
            TypeId = typeId,
            GameStatus = MatchStatus.Running,
            Version = new MatchVersion(1),
            LastEntityId = lastEntityId
        });
        snapshot.Turns.Cycle.Should().Equal(turns.Cycle);
        snapshot.Turns.Queue.Should().Equal(turns.Queue);
        snapshot.Entities.Should().ContainSingle();

        var capturedCard = snapshot.Entities.Get<Card>(card.Id);
        capturedCard.Should().NotBeSameAs(card);
        capturedCard.Get<OwnerComponent>().Should().Be(owner);
    }

    [Fact(DisplayName = "Can start an authoritative match and return its initial event batch at version one.")]
    [Trait("Category", "Unit")]
    public void CanStartGame()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        IMatchEvent[] events = [new MatchStartedEvent(matchId), new TurnStartedEvent(matchId, new(1))];

        var statusChangeCalls = 0;
        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);
        state.Setup(x => x.ChangeStatus(MatchStatus.Running))
            .Callback(() => statusChangeCalls++);

        var produceCalls = 0;
        var producer = new Mock<IMatchEventProducer>(MockBehavior.Strict);
        producer.Setup(x => x.Produce(It.Is<MatchStartedEvent>(e => e.MatchId == matchId)))
            .Callback(() => produceCalls++)
            .Returns(events);

        var match = new MasterMatch(
            matchId,
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            producer.Object,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var result = match.Start();

        // Assert
        var executed = result.Should().BeOfType<ExecutedResult>().Subject;
        executed.Batch.Events.Should().Equal(events);
        executed.MatchVersion.Should().Be(new MatchVersion(1));
        match.Version.Should().Be(executed.MatchVersion);
        statusChangeCalls.Should().Be(1);
        produceCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Can restore a created authoritative match from its recorded start batch.")]
    [Trait("Category", "Unit")]
    public void CanApplyRecordedStart()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        IMatchEvent[] events = [new MatchStartedEvent(matchId), new TurnStartedEvent(matchId, new(1))];
        var batch = new MatchEventsBatch(new MatchVersion(1), events);

        var applied = new List<IMatchEvent>();
        var applier = new Mock<IMatchEventApplier>(MockBehavior.Strict);
        applier.Setup(x => x.Apply(It.IsAny<IMatchEvent>()))
            .Callback<IMatchEvent>(applied.Add);

        var match = new MasterMatch(
            matchId,
            new GameTypeId(1),
            new MatchState(new TurnAutomat()),
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            applier.Object,
            Mock.Of<IMatchEventProducer>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        match.Apply(batch);

        // Assert
        match.State.Status.Should().Be(MatchStatus.Running);
        applied.Should().Equal(events);
        match.Version.Should().Be(batch.MatchVersion);
    }

    [Fact(DisplayName = "Validates before producing events and advancing the version.")]
    [Trait("Category", "Unit")]
    public void CanExecuteCommand()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var commandEvent = new TurnEndedEvent(matchId, new EntityId(1));

        var calls = new List<string>();

        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Running);

        var command = new Mock<ICommand>(MockBehavior.Strict);
        command.SetupGet(x => x.MatchId)
            .Returns(matchId);
        command.Setup(x => x.YieldGameEvent())
            .Callback(() => calls.Add("command"))
            .Returns(commandEvent);

        var validator = new Mock<ICommandValidator>(MockBehavior.Strict);
        validator.Setup(x => x.Validate(command.Object))
            .Callback(() => calls.Add("validate"))
            .Returns(CommandValidationResult.Passed);

        var producer = new Mock<IMatchEventProducer>(MockBehavior.Strict);
        producer.Setup(x => x.Produce(commandEvent))
            .Callback(() => calls.Add("produce"))
            .Returns([commandEvent]);

        var match = new MasterMatch(
            matchId,
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            producer.Object,
            validator.Object);
        match.Apply(new MatchEventsBatch(new MatchVersion(1), []));

        // Act
        var result = match.Execute(command.Object);

        // Assert
        var executed = result.Should().BeOfType<ExecutedResult>().Subject;
        executed.Batch.Events.Should().Equal(commandEvent);
        executed.MatchVersion.Should().Be(new MatchVersion(2));
        match.Version.Should().Be(executed.MatchVersion);
        calls.Should().Equal("validate", "command", "produce");
    }

    [Fact(DisplayName = "Rejects without yielding events or advancing the version.")]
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

        var match = new MasterMatch(
            matchId,
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<IMatchEventProducer>(MockBehavior.Strict),
            validator.Object);

        match.Apply(new MatchEventsBatch(new MatchVersion(1), []));

        // Act
        var result = match.Execute(command.Object);

        // Assert
        var rejected = result.Should().BeOfType<RejectedResult>().Which;
        rejected.StatusCode.Should().Be(1207);
        rejected.MatchVersion.Should().Be(new MatchVersion(1));
        match.Version.Should().Be(new MatchVersion(1));
        validationCalls.Should().Be(1);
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

        var match = new MasterMatch(
            matchId,
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<IMatchEventProducer>(MockBehavior.Strict),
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

        var match = new MasterMatch(
            matchId,
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<IMatchEventProducer>(MockBehavior.Strict),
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

        var match = new MasterMatch(
            new(Guid.NewGuid()),
            new GameTypeId(1),
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<IMatchEventProducer>(MockBehavior.Strict),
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
        var match = new MasterMatch(
            new(Guid.NewGuid()),
            new GameTypeId(1),
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<IMatchEventProducer>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => match.Execute(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Theory(DisplayName = "Cannot start an authoritative match outside the created state.")]
    [InlineData(MatchStatus.Running)]
    [InlineData(MatchStatus.Finished)]
    [InlineData(MatchStatus.Aborted)]
    [Trait("Category", "Unit")]
    public void CanNotStartOutsideCreatedState(MatchStatus status)
    {
        // Arrange
        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(status);

        var match = new MasterMatch(
            new(Guid.NewGuid()),
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            Mock.Of<IMatchEventProducer>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Start());

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
        match.Version.Should().Be(MatchVersion.Default);
    }

    [Fact(DisplayName = "Can propagate an event producer failure to the caller.")]
    [Trait("Category", "Unit")]
    public void CanPropagateProducerFailure()
    {
        // Arrange
        var state = new Mock<IMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);
        state.Setup(x => x.ChangeStatus(MatchStatus.Running));

        var producer = new Mock<IMatchEventProducer>(MockBehavior.Strict);
        producer.Setup(x => x.Produce(It.IsAny<MatchStartedEvent>()))
            .Throws<InvalidOperationException>();

        var match = new MasterMatch(
            new(Guid.NewGuid()),
            new GameTypeId(1),
            state.Object,
            Mock.Of<IEntityIdProvider>(MockBehavior.Strict),
            Mock.Of<IMatchEventApplier>(MockBehavior.Strict),
            producer.Object,
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            match.Start());

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }
}
