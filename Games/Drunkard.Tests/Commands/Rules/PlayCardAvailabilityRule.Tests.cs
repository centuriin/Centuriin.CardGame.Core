using Centuriin.CardGame.Core.Drunkard.Commands;
using Centuriin.CardGame.Core.Drunkard.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Commands.Rules;

public sealed class PlayCardAvailabilityRuleTests
{
    [Fact(DisplayName = "Can create the play card availability rule.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var exception = Record.Exception(() => new PlayCardAvailabilityRule());

        // Assert
        exception.Should().BeNull();
    }

    [Theory(DisplayName = "Requires a card the actor owns in their hand.")]
    [InlineData(10, 1, CommandReason.NONE)]
    [InlineData(11, 1, DrunkardReason.EMPTY_HAND)]
    [InlineData(10, 2, DrunkardReason.EMPTY_HAND)]
    [InlineData(12, 1, DrunkardReason.EMPTY_HAND)]
    [Trait("Category", "Unit")]
    public void CanCheckPlayCardAvailability(
        int cardZoneId,
        int cardOwnerId,
        int statusCode)
    {
        // Arrange
        var actor = new PlayerId(Guid.NewGuid());
        var owner = new OwnerComponent(new(1));

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns(
            [
                new(new(1), [new PlayerIdentifierComponent(actor)]),
                new(new(2), [new PlayerIdentifierComponent(new(Guid.NewGuid()))])
            ]);
        entities.Setup(x => x.Query<Zone>())
            .Returns(
            [
                new(new(11), [new ZoneRoleComponent(ZoneRole.Slot), owner]),
                new(
                    new(12),
                    [new ZoneRoleComponent(ZoneRole.Hand), new OwnerComponent(new(2))]),
                new(new(10), [new ZoneRoleComponent(ZoneRole.Hand), owner])
            ]);
        entities.Setup(x => x.Query<Card>())
            .Returns(
            [
                new(
                    new(20),
                    [
                        new OwnerComponent(new(cardOwnerId)),
                        new ZoneComponent(new(cardZoneId))
                    ])
            ]);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        // Act
        var result = new PlayCardAvailabilityRule()
            .Check(new PlayCardCommand(new(Guid.NewGuid()), actor), state.Object);

        // Assert
        result.StatusCode.Should().Be(statusCode);
    }

    [Fact(DisplayName = "Rejects a known actor whose hand is empty.")]
    [Trait("Category", "Unit")]
    public void CanRejectEmptyHand()
    {
        // Arrange
        var actor = new PlayerId(Guid.NewGuid());

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([new(EntityId.Default, [new PlayerIdentifierComponent(actor)])]);
        entities.Setup(x => x.Query<Zone>())
            .Returns(
            [
                new(
                    new(10),
                    [
                        new ZoneRoleComponent(ZoneRole.Hand),
                        new OwnerComponent(EntityId.Default)
                    ])
            ]);
        entities.Setup(x => x.Query<Card>())
            .Returns([]);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        // Act
        var result = new PlayCardAvailabilityRule()
            .Check(new PlayCardCommand(new(Guid.NewGuid()), actor), state.Object);

        // Assert
        result.StatusCode.Should().Be(DrunkardReason.EMPTY_HAND);
    }

    [Fact(DisplayName = "Rejects an unknown actor before querying hand zones.")]
    [Trait("Category", "Unit")]
    public void CanRejectUnknownActor()
    {
        // Arrange
        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns(
            [
                new(new(1), [new PlayerIdentifierComponent(new(Guid.NewGuid()))]),
                new(new(2), [])
            ]);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        // Act
        var result = new PlayCardAvailabilityRule()
            .Check(
                new PlayCardCommand(new(Guid.NewGuid()), new(Guid.NewGuid())),
                state.Object);

        // Assert
        result.StatusCode.Should().Be(CommandReason.UNKNOWN_ACTOR);
    }

    [Fact(DisplayName = "Fails on duplicate actors before querying hand zones.")]
    [Trait("Category", "Unit")]
    public void CanNotCheckWithDuplicateActor()
    {
        // Arrange
        var actor = new PlayerId(Guid.NewGuid());

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns(
            [
                new(new(1), [new PlayerIdentifierComponent(actor)]),
                new(new(2), [new PlayerIdentifierComponent(actor)])
            ]);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        // Act
        var exception = Record.Exception(() => new PlayCardAvailabilityRule().Check(
            new PlayCardCommand(new(Guid.NewGuid()), actor),
            state.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Theory(DisplayName = "Requires exactly one hand belonging to the actor.")]
    [InlineData(2, 2)]
    [InlineData(1, 1)]
    [Trait("Category", "Unit")]
    public void CanNotCheckWithInvalidHands(int firstOwnerId, int secondOwnerId)
    {
        // Arrange
        var actor = new PlayerId(Guid.NewGuid());
        var hand = new ZoneRoleComponent(ZoneRole.Hand);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([new(new(1), [new PlayerIdentifierComponent(actor)])]);
        entities.Setup(x => x.Query<Zone>())
            .Returns(
            [
                new(new(10), [hand, new OwnerComponent(new(firstOwnerId))]),
                new(new(11), [hand, new OwnerComponent(new(secondOwnerId))])
            ]);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        // Act
        var exception = Record.Exception(() => new PlayCardAvailabilityRule().Check(
            new PlayCardCommand(new(Guid.NewGuid()), actor),
            state.Object));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }
}
