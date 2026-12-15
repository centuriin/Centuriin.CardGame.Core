using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Profiles;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Engine.Models.Profiles.Commands;
using Centuriin.CardGame.Core.Engine.Models.Profiles.Pipeline;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Profiles;

public sealed class DefaultProfileTests
{
    [Fact(DisplayName = "Registers a single consumer for dealt cards.")]
    [Trait("Category", "Unit")]
    public void CanConfigureCardMovement()
    {
        // Arrange
        var movementRegistrations = 0;
        var dealSubscriptions = 0;
        var pipeline = new Mock<IConfigurableGamePipeline>(MockBehavior.Strict);

        var otherSystem = new Mock<IConfigurableSystem>(MockBehavior.Strict);
        otherSystem.SetupGet(x => x.Pipeline)
            .Returns(pipeline.Object);
        otherSystem.Setup(x => x.ForEvent<MatchStartedEvent>())
            .Returns(otherSystem.Object);
        otherSystem.Setup(x => x.ForEvent<TurnFlowDefinedEvent>())
            .Returns(otherSystem.Object);
        otherSystem.Setup(x => x.ForEvent<TurnEndedEvent>())
            .Returns(otherSystem.Object);

        var movement = new Mock<IConfigurableSystem>(MockBehavior.Strict);
        movement.Setup(x => x.ForEvent<CardDealtEvent>())
            .Callback(() => dealSubscriptions++)
            .Returns(movement.Object);

        pipeline.Setup(x => x.Add<DefaultSetupTurnFlowSystem>())
            .Returns(otherSystem.Object);
        pipeline.Setup(x => x.Add<DefaultDealerSystem>())
            .Returns(otherSystem.Object);
        pipeline.Setup(x => x.Add<DefaultTurnFlowSystem>())
            .Returns(otherSystem.Object);
        pipeline.Setup(x => x.Add<DefaultCardMovementSystem>())
            .Callback(() => movementRegistrations++)
            .Returns(movement.Object);

        // Act
        DefaultProfile.Instance.Configure(pipeline.Object);

        // Assert
        movementRegistrations.Should().Be(1);
        dealSubscriptions.Should().Be(1);
    }

    [Fact(DisplayName = "Can apply the active-player rule to registered commands.")]
    [Trait("Category", "Unit")]
    public void CanConfigureGeneralCommandRule()
    {
        // Arrange
        var registrationCalls = 0;
        var builder = new Mock<IConfigurableCommandValidator>(MockBehavior.Strict);
        builder.Setup(x => x.AddGeneralRule<ActorIsActivePlayerRule>())
            .Callback(() => registrationCalls++)
            .Returns(builder.Object);

        // Act
        DefaultProfile.Instance.Configure(builder.Object);

        // Assert
        registrationCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot configure a default pipeline without a builder.")]
    [Trait("Category", "Unit")]
    public void CanNotConfigureWithoutPipeline()
    {
        // Act
        var exception = Record.Exception(() =>
            DefaultProfile.Instance.Configure((IConfigurableGamePipeline)null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot configure default command rules without a builder.")]
    [Trait("Category", "Unit")]
    public void CanNotConfigureWithoutCommandValidator()
    {
        // Act
        var exception = Record.Exception(() =>
            DefaultProfile.Instance.Configure((IConfigurableCommandValidator)null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
