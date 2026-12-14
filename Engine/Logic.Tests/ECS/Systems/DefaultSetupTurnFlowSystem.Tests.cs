using Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.ECS.Systems;

public sealed class DefaultSetupTurnFlowSystemTests
{
    [Fact(DisplayName = "Can create.")]
    [Trait("Category", "Unit")]
    public void CanCreate()
    {
        // Act
        var exception = Record.Exception(() =>
            new DefaultSetupTurnFlowSystem(
                Mock.Of<IRandomProvider>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeNull();
    }

    [Fact(DisplayName = "Can not create without random provider.")]
    [Trait("Category", "Unit")]
    public void CanNotCreateWithoutRandomProvider()
    {
        // Act
        var exception = Record.Exception(() =>
            new DefaultSetupTurnFlowSystem(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can define a cyclic turn order containing every participant exactly once and excluding the bank.")]
    [Trait("Category", "Unit")]
    public void CanDefineParticipantTurnOrder()
    {
        // Arrange
        Player[] players = [
            new(EntityId.Default, [new PlayerRoleComponent(PlayerRole.Bank)]),
            new(new(1), [new PlayerRoleComponent(PlayerRole.Participant)]),
            new(new(2), [new PlayerRoleComponent(PlayerRole.Participant)]),
            new(new(3))
        ];

        var matchId = new MatchId(Guid.NewGuid());

        var events = new List<TurnFlowDefinedEvent>();

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns(players);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<TurnFlowDefinedEvent>()))
            .Callback<IMatchEvent>(e => events.Add((TurnFlowDefinedEvent)e));

        var randomProvider = new Mock<IRandomProvider>(MockBehavior.Strict);
        randomProvider.Setup(x => x.Shuffle(
                It.IsAny<IEnumerable<EntityId>>()))
            .Returns((IEnumerable<EntityId> input) => input);

        var system = new DefaultSetupTurnFlowSystem(randomProvider.Object);

        // Act
        system.OnEvent(new MatchStartedEvent(matchId), state.Object, writer.Object);

        // Assert
        events.Should().ContainSingle();
        events[0].MatchId.Should().Be(matchId);
        events[0].IsCycled.Should().BeTrue();
        events[0].InitialPlayerTurnsOrder.Should().BeEquivalentTo(new EntityId[] { new(1), new(2) });
    }

    [Fact(DisplayName = "Cannot define turn order without participants.")]
    [Trait("Category", "Unit")]
    public void CanNotDefineEmptyTurnOrder()
    {
        // Arrange
        Player[] players = [new(EntityId.Default, [new PlayerRoleComponent(PlayerRole.Bank)])];

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns(players);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var randomProvider = new Mock<IRandomProvider>(MockBehavior.Strict);
        randomProvider.Setup(x => x.Shuffle(
                It.IsAny<IEnumerable<EntityId>>()))
            .Returns((IEnumerable<EntityId> input) => input);

        var system = new DefaultSetupTurnFlowSystem(randomProvider.Object);

        // Act
        var exception = Record.Exception(() =>
            system.OnEvent(
                new MatchStartedEvent(new(Guid.NewGuid())),
                state.Object,
                Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentException>();
    }

    [Fact(DisplayName = "Cannot configure turn order without an event.")]
    [Trait("Category", "Unit")]
    public void CanNotHandleWithoutEvent()
    {
        // Arrange
        var system = new DefaultSetupTurnFlowSystem(
            Mock.Of<IRandomProvider>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            system.OnEvent(
                null!,
                Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict),
                Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot configure turn order without match state.")]
    [Trait("Category", "Unit")]
    public void CanNotHandleWithoutState()
    {
        // Arrange
        var system = new DefaultSetupTurnFlowSystem(
            Mock.Of<IRandomProvider>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            system.OnEvent(
                new MatchStartedEvent(new(Guid.NewGuid())),
                null!,
                Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot configure turn order without an event writer.")]
    [Trait("Category", "Unit")]
    public void CanNotHandleWithoutWriter()
    {
        // Arrange
        var system = new DefaultSetupTurnFlowSystem(
            Mock.Of<IRandomProvider>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            system.OnEvent(
                new MatchStartedEvent(new(Guid.NewGuid())),
                Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
