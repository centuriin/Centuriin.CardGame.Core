using Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Logic.Profiles.Pipeline;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Engine.Models.Profiles;
using Centuriin.CardGame.Core.Engine.Models.Profiles.Pipeline;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Profiles.Pipeline;

public sealed class GamePipelineLoaderTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var loader = new GamePipelineLoader(
            Mock.Of<IConsumingSubscriberDispatcher>(MockBehavior.Strict),
            Mock.Of<IProducingSubscriberDispatcher>(MockBehavior.Strict),
            Mock.Of<ISystemFactory>(MockBehavior.Strict));

        // Assert
        loader.Should().NotBeNull();
    }

    [Fact(DisplayName = "Cannot be created without a consuming dispatcher.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutConsumingDispatcher()
    {
        // Act
        var exception = Record.Exception(() =>
            new GamePipelineLoader(
                null!,
                Mock.Of<IProducingSubscriberDispatcher>(MockBehavior.Strict),
                Mock.Of<ISystemFactory>(MockBehavior.Strict)));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a producing dispatcher.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutProducingDispatcher()
    {
        // Act
        var exception = Record.Exception(() =>
            new GamePipelineLoader(
                Mock.Of<IConsumingSubscriberDispatcher>(MockBehavior.Strict),
                null!,
                Mock.Of<ISystemFactory>(MockBehavior.Strict)));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a system factory.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutSystemFactory()
    {
        // Act
        var exception = Record.Exception(() =>
            new GamePipelineLoader(
                Mock.Of<IConsumingSubscriberDispatcher>(MockBehavior.Strict),
                Mock.Of<IProducingSubscriberDispatcher>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can load configured systems in pipeline order.")]
    [Trait("Category", "Unit")]
    public void CanLoadConfiguredSystems()
    {
        // Arrange
        var turn = Mock.Of<ITurnSystem>(MockBehavior.Strict);

        var movement = Mock.Of<ICardSystem>(MockBehavior.Strict);

        var calls = new List<string>();

        var profile = new Mock<IGameProfile>(MockBehavior.Strict);
        profile.Setup(x => x.Configure(It.IsAny<IConfigurableGamePipeline>()))
            .Callback<IConfigurableGamePipeline>(pipeline =>
            {
                calls.Add("configure");
                pipeline.Add<ITurnSystem>()
                    .ForEvent<TurnEndedEvent>();

                pipeline.Add<ICardSystem>()
                    .ForEvent<CardDealtEvent>();
            });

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

        var context = new MatchLoadingContext(
            profile.Object,
            new MatchSnapshot(new(Guid.NewGuid()), MatchStatus.Created, MatchVersion.Default, new(3), new([], []), []));
        var loader = new GamePipelineLoader(
            consuming.Object,
            producing.Object,
            factory.Object);

        // Act
        loader.Load(Mock.Of<IMatch>(MockBehavior.Strict), context);

        // Assert
        calls.Should().Equal(
            "configure",
            "create-turn",
            "consume-turn",
            "produce-turn",
            "create-movement",
            "consume-movement");
    }

    [Fact(DisplayName = "Cannot load without a match.")]
    [Trait("Category", "Unit")]
    public void CannotLoadWithoutMatch()
    {
        // Arrange
        var context = new MatchLoadingContext(
            Mock.Of<IGameProfile>(MockBehavior.Strict),
            new MatchSnapshot(new(Guid.NewGuid()), MatchStatus.Created, MatchVersion.Default, new(3), new([], []), []));
        var loader = new GamePipelineLoader(
            Mock.Of<IConsumingSubscriberDispatcher>(MockBehavior.Strict),
            Mock.Of<IProducingSubscriberDispatcher>(MockBehavior.Strict),
            Mock.Of<ISystemFactory>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => loader.Load(null!, context));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot load without a context.")]
    [Trait("Category", "Unit")]
    public void CannotLoadWithoutContext()
    {
        // Arrange
        var loader = new GamePipelineLoader(
            Mock.Of<IConsumingSubscriberDispatcher>(MockBehavior.Strict),
            Mock.Of<IProducingSubscriberDispatcher>(MockBehavior.Strict),
            Mock.Of<ISystemFactory>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            loader.Load(Mock.Of<IMatch>(MockBehavior.Strict), null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot create systems when profile configuration fails.")]
    [Trait("Category", "Unit")]
    public void CannotLoadWhenProfileConfigurationFails()
    {
        // Arrange
        var profile = new Mock<IGameProfile>(MockBehavior.Strict);
        profile.Setup(x => x.Configure(It.IsAny<IConfigurableGamePipeline>()))
            .Throws<InvalidOperationException>();

        var context = new MatchLoadingContext(
            profile.Object,
            new MatchSnapshot(new(Guid.NewGuid()), MatchStatus.Created, MatchVersion.Default, new(3), new([], []), []));
        var loader = new GamePipelineLoader(
            Mock.Of<IConsumingSubscriberDispatcher>(MockBehavior.Strict),
            Mock.Of<IProducingSubscriberDispatcher>(MockBehavior.Strict),
            Mock.Of<ISystemFactory>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            loader.Load(Mock.Of<IMatch>(MockBehavior.Strict), context));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<InvalidOperationException>();
    }

    public interface ITurnSystem :
        ISystem,
        IConsumingSubscriber<TurnEndedEvent>,
        IProducingSubscriber<TurnEndedEvent>;

    public interface ICardSystem :
        ISystem,
        IConsumingSubscriber<CardDealtEvent>;
}
