using Centuriin.CardGame.Core.Drunkard.Commands;
using Centuriin.CardGame.Core.Drunkard.Commands.Rules;
using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Engine.Models.Profiles.Commands;
using Centuriin.CardGame.Core.Engine.Models.Profiles.Pipeline;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

public sealed class GameProfileTests
{
    [Fact(DisplayName = "Uses the default pipeline and replaces its startup dealer.")]
    [Trait("Category", "Unit")]
    public void CanConfigureStartupDealer()
    {
        // Arrange
        var calls = new List<string>();
        var pipeline = new Mock<IConfigurableGamePipeline>(MockBehavior.Strict);

        var otherSystem = new Mock<IConfigurableSystem>(MockBehavior.Strict);
        otherSystem.SetupGet(x => x.Pipeline)
            .Returns(pipeline.Object);
        otherSystem.Setup(x => x.ForEvent<PlayCardEvent>())
            .Returns(otherSystem.Object);
        otherSystem.Setup(x => x.ForEvent<CardPlayedEvent>())
            .Returns(otherSystem.Object);
        otherSystem.Setup(x => x.ForEvent<TurnEndedEvent>())
            .Returns(otherSystem.Object);
        otherSystem.Setup(x => x.ForEvent<HandRefilledEvent>())
            .Returns(otherSystem.Object);
        otherSystem.Setup(x => x.ForEvent<BattleDisputedEvent>())
            .Returns(otherSystem.Object);
        otherSystem.Setup(x => x.ForEvent<BattleResolvedEvent>())
            .Returns(otherSystem.Object);
        otherSystem.Setup(x => x.ForEvent<MatchWonEvent>())
            .Returns(otherSystem.Object);
        otherSystem.Setup(x => x.ForEvent<MatchDrawnEvent>())
            .Returns(otherSystem.Object);

        var dealer = new Mock<IConfigurableSystem>(MockBehavior.Strict);
        dealer.SetupGet(x => x.Pipeline)
            .Returns(pipeline.Object);
        dealer.Setup(x => x.ForEvent<MatchStartedEvent>())
            .Callback(() => calls.Add("register-start-handler"))
            .Returns(dealer.Object);

        pipeline.Setup(x => x.Add<PlayCardSystem>())
            .Returns(otherSystem.Object);
        pipeline.Setup(x => x.UseDefaultProfile())
            .Callback(() => calls.Add("use-default-profile"))
            .Returns(pipeline.Object);
        pipeline.Setup(x => x.AddBefore<DefaultTurnFlowSystem, HandRefillSystem>())
            .Returns(otherSystem.Object);
        pipeline.Setup(x => x.Replace<DefaultDealerSystem, DealerSystem>())
            .Callback(() => calls.Add("replace-dealer"))
            .Returns(dealer.Object);
        pipeline.Setup(x => x.Add<BattleSystem>())
            .Returns(otherSystem.Object);
        pipeline.Setup(x => x.Add<DisputeSystem>())
            .Returns(otherSystem.Object);
        pipeline.Setup(x => x.Add<BattleAwardSystem>())
            .Returns(otherSystem.Object);
        pipeline.Setup(x => x.Add<VictorySystem>())
            .Returns(otherSystem.Object);

        var profile = new GameProfile();

        // Act
        profile.Configure(pipeline.Object);

        // Assert
        calls.Should().Equal(
            "use-default-profile",
            "replace-dealer",
            "register-start-handler");
    }

    [Fact(DisplayName = "Registers the active player and card availability rules.")]
    [Trait("Category", "Unit")]
    public void CanConfigurePlayCardValidation()
    {
        // Arrange
        var calls = new List<string>();
        var validation = new Mock<IConfigurableCommandValidation<PlayCardCommand>>(
            MockBehavior.Strict);
        validation.Setup(x => x.AddRule<PlayCardAvailabilityRule>())
            .Callback(() => calls.Add("play card availability"))
            .Returns(validation.Object);

        var configuration = new Mock<IConfigurableCommandValidator>(
            MockBehavior.Strict);
        configuration.Setup(x => x.AddGeneralRule<ActorIsActivePlayerRule>())
            .Callback(() => calls.Add("active player"))
            .Returns(configuration.Object);
        configuration.Setup(x => x.AddValidation<PlayCardCommand>())
            .Returns(validation.Object);

        // Act
        new GameProfile().Configure(configuration.Object);

        // Assert
        calls.Should().Equal("active player", "play card availability");
    }
}
