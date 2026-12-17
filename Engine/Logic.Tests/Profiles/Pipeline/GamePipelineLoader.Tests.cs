using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Logic.Profiles.Pipeline;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.ECS;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Engine.Models.Profiles;
using Centuriin.CardGame.Core.Engine.Models.Profiles.Pipeline;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Profiles.Pipeline;

using ProfileAccessor =
    IMatchContextAccessor<MatchGameProfileContextRequest, MatchGameProfileContext>;

public sealed class GamePipelineLoaderTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var exception = Record.Exception(() =>
            new GamePipelineLoader(
                Mock.Of<ProfileAccessor>(MockBehavior.Strict),
                Mock.Of<IConsumingSubscriberDispatcher>(MockBehavior.Strict),
                Mock.Of<IProducingSubscriberDispatcher>(MockBehavior.Strict),
                Mock.Of<ISystemFactory>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeNull();
    }

    [Fact(DisplayName = "Cannot be created without a profile context accessor.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutContextAccessor()
    {
        // Act
        var exception = Record.Exception(() =>
            new GamePipelineLoader(
                null!,
                Mock.Of<IConsumingSubscriberDispatcher>(MockBehavior.Strict),
                Mock.Of<IProducingSubscriberDispatcher>(MockBehavior.Strict),
                Mock.Of<ISystemFactory>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a consuming dispatcher.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutConsumingDispatcher()
    {
        // Act
        var exception = Record.Exception(() =>
            new GamePipelineLoader(
                Mock.Of<ProfileAccessor>(MockBehavior.Strict),
                null!,
                Mock.Of<IProducingSubscriberDispatcher>(MockBehavior.Strict),
                Mock.Of<ISystemFactory>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a producing dispatcher.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutProducingDispatcher()
    {
        // Act
        var exception = Record.Exception(() =>
            new GamePipelineLoader(
                Mock.Of<ProfileAccessor>(MockBehavior.Strict),
                Mock.Of<IConsumingSubscriberDispatcher>(MockBehavior.Strict),
                null!,
                Mock.Of<ISystemFactory>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a system factory.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutSystemFactory()
    {
        // Act
        var exception = Record.Exception(() =>
            new GamePipelineLoader(
                Mock.Of<ProfileAccessor>(MockBehavior.Strict),
                Mock.Of<IConsumingSubscriberDispatcher>(MockBehavior.Strict),
                Mock.Of<IProducingSubscriberDispatcher>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Registers configured handlers in pipeline order.")]
    [Trait("Category", "Unit")]
    public async Task CanLoadConfiguredSystemsAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var turn = Mock.Of<ITurnSystem>(MockBehavior.Strict);

        var movement = Mock.Of<ICardSystem>(MockBehavior.Strict);

        var calls = new List<string>();

        var profile = new Mock<IGameProfile>(MockBehavior.Strict);
        profile.Setup(x => x.Configure(It.IsAny<IConfigurableGamePipeline>()))
            .Callback<IConfigurableGamePipeline>(pipeline =>
            {
                pipeline.Add<ITurnSystem>()
                    .ForEvent<TurnEndedEvent>();

                pipeline.Add<ICardSystem>()
                    .ForEvent<CardDealtEvent>();
            });

        var accessor = new Mock<ProfileAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchGameProfileContextRequest>(request =>
                    request.MatchId == matchId),
                token))
            .ReturnsAsync(new MatchGameProfileContext(matchId, profile.Object));

        var factory = new Mock<ISystemFactory>(MockBehavior.Strict);
        factory.Setup(x => x.Create<ITurnSystem>())
            .Callback(() => calls.Add("create-turn"))
            .Returns(turn);
        factory.Setup(x => x.Create<ICardSystem>())
            .Callback(() => calls.Add("create-movement"))
            .Returns(movement);

        var consuming = new Mock<IConsumingSubscriberDispatcher>(MockBehavior.Strict);
        consuming.Setup(x => x.Register<TurnEndedEvent>(turn))
            .Callback(() => calls.Add("consume-turn"));
        consuming.Setup(x => x.Register<CardDealtEvent>(movement))
            .Callback(() => calls.Add("consume-movement"));

        var producing = new Mock<IProducingSubscriberDispatcher>(MockBehavior.Strict);
        producing.Setup(x => x.Register<TurnEndedEvent>(turn))
            .Callback(() => calls.Add("produce-turn"));

        var loader = new GamePipelineLoader(
            accessor.Object,
            consuming.Object,
            producing.Object,
            factory.Object);

        // Act
        await loader.LoadAsync(
            Mock.Of<IMatch>(x => x.Id == matchId, MockBehavior.Strict),
            token);

        // Assert
        calls.Should().Equal(
            "create-turn",
            "consume-turn",
            "produce-turn",
            "create-movement",
            "consume-movement");
    }

    [Fact(DisplayName = "Skips pipeline loading after cancellation.")]
    [Trait("Category", "Unit")]
    public async Task CanNotLoadAfterCancellationAsync()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);

        var loader = new GamePipelineLoader(
            Mock.Of<ProfileAccessor>(MockBehavior.Strict),
            Mock.Of<IConsumingSubscriberDispatcher>(MockBehavior.Strict),
            Mock.Of<IProducingSubscriberDispatcher>(MockBehavior.Strict),
            Mock.Of<ISystemFactory>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            loader.LoadAsync(Mock.Of<IMatch>(MockBehavior.Strict), token));

        // Assert
        exception.Should().BeOfType<OperationCanceledException>();
    }

    [Fact(DisplayName = "Propagates profile errors before creating systems.")]
    [Trait("Category", "Unit")]
    public async Task CanPropagateProfileFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var accessor = new Mock<ProfileAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchGameProfileContextRequest>(request =>
                    request.MatchId == matchId),
                token))
            .Throws<InvalidOperationException>();

        var loader = new GamePipelineLoader(
            accessor.Object,
            Mock.Of<IConsumingSubscriberDispatcher>(MockBehavior.Strict),
            Mock.Of<IProducingSubscriberDispatcher>(MockBehavior.Strict),
            Mock.Of<ISystemFactory>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            loader.LoadAsync(
                Mock.Of<IMatch>(x => x.Id == matchId, MockBehavior.Strict),
                token));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    public interface ITurnSystem :
        ISystem,
        IConsumingSubscriber<TurnEndedEvent>,
        IProducingSubscriber<TurnEndedEvent>;

    public interface ICardSystem :
        ISystem,
        IConsumingSubscriber<CardDealtEvent>;
}
