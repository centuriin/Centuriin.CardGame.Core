using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Events.Dispatching;

public sealed class MatchEventDispatcherTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchEventDispatcher(
                Mock.Of<IMatchState>(MockBehavior.Strict),
                Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
                Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeNull();
    }

    [Fact(DisplayName = "Cannot be created without match state.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutGameState()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchEventDispatcher(
                null!,
                Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
                Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without an event bus writer.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutEventBusWriter()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchEventDispatcher(
                Mock.Of<IMatchState>(MockBehavior.Strict),
                null!,
                Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a logger.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutLogger()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchEventDispatcher(
                Mock.Of<IMatchState>(MockBehavior.Strict),
                Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot register a null producing subscriber.")]
    [Trait("Category", "Unit")]
    public void CanNotRegisterNullProducingSubscriber()
    {
        // Arrange
        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            dispatcher.Register((IProducingSubscriber<MatchStartedEvent>)null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot register a producing subscriber after disposal.")]
    [Trait("Category", "Unit")]
    public void CanNotRegisterProducingSubscriberAfterDispose()
    {
        // Arrange
        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));

        dispatcher.Dispose();

        // Act
        var exception = Record.Exception(() =>
            dispatcher.Register(
                Mock.Of<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ObjectDisposedException>();
    }

    [Fact(DisplayName = "Cannot unregister a null producing subscriber.")]
    [Trait("Category", "Unit")]
    public void CanNotUnregisterNullProducingSubscriber()
    {
        // Arrange
        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            dispatcher.Unregister((IProducingSubscriber<MatchStartedEvent>)null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot unregister a producing subscriber after disposal.")]
    [Trait("Category", "Unit")]
    public void CanNotUnregisterProducingSubscriberAfterDispose()
    {
        // Arrange
        var subscriber = Mock.Of<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);

        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));
        dispatcher.Register(subscriber);

        dispatcher.Dispose();

        // Act
        var exception = Record.Exception(() =>
            dispatcher.Unregister(subscriber));

        // Assert
        exception.Should().BeOfType<ObjectDisposedException>();
    }

    [Fact(DisplayName = "Cannot unregister a producing subscriber for an unregistered event type.")]
    [Trait("Category", "Unit")]
    public void CanNotUnregisterUnknownProducingEventType()
    {
        // Arrange
        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            dispatcher.Unregister(
                Mock.Of<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<EngineException>();
    }

    [Fact(DisplayName = "Can deliver to matching producing event types and subscribers in registration order.")]
    [Trait("Category", "Unit")]
    public void CanPublishToProducingSubscribersInOrder()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var gameState = Mock.Of<IMatchState>(MockBehavior.Strict);

        var writer = Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict);

        var logger = new Mock<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(false);

        var calls = new List<string>();

        var general = new Mock<IProducingSubscriber<IMatchEvent>>(MockBehavior.Strict);
        general.Setup(x => x.OnEvent(@event, gameState, writer))
            .Callback(() => calls.Add("general"));

        var first = new Mock<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);
        first.Setup(x => x.OnEvent(@event, gameState, writer))
            .Callback(() => calls.Add("first"));

        var second = new Mock<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);
        second.Setup(x => x.OnEvent(@event, gameState, writer))
            .Callback(() => calls.Add("second"));

        var dispatcher = new MatchEventDispatcher(
            gameState,
            writer,
            logger.Object);
        dispatcher.Register(general.Object);
        dispatcher.Register(first.Object);
        dispatcher.Register(Mock.Of<IProducingSubscriber<TurnEndedEvent>>(MockBehavior.Strict));
        dispatcher.Register(second.Object);
        dispatcher.Register(Mock.Of<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict));

        // Act
        ((IProducingSubscriberDispatcher)dispatcher).Publish(@event);

        // Assert
        calls.Should().Equal("general", "first", "second");
    }

    [Fact(DisplayName = "Can publish without producing subscribers.")]
    [Trait("Category", "Unit")]
    public void CanPublishWithoutProducingSubscribers()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));
        dispatcher.Register(Mock.Of<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            ((IProducingSubscriberDispatcher)dispatcher).Publish(@event));

        // Assert
        exception.Should().BeNull();
    }

    [Fact(DisplayName = "Can unregister a producing subscriber while retaining the others.")]
    [Trait("Category", "Unit")]
    public void CanUnregisterProducingSubscriber()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var gameState = Mock.Of<IMatchState>(MockBehavior.Strict);

        var writer = Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict);

        var logger = new Mock<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(false);

        var removed = Mock.Of<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);

        var calls = 0;
        var remaining = new Mock<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);
        remaining.Setup(x => x.OnEvent(@event, gameState, writer)).Callback(() => calls++);

        var dispatcher = new MatchEventDispatcher(
            gameState,
            writer,
            logger.Object);
        dispatcher.Register(removed);
        dispatcher.Register(remaining.Object);

        // Act
        dispatcher.Unregister(removed);

        ((IProducingSubscriberDispatcher)dispatcher).Publish(@event);

        // Assert
        calls.Should().Be(1);
    }

    [Fact(DisplayName = "Can register again after unregistering the last producing subscriber.")]
    [Trait("Category", "Unit")]
    public void CanRegisterAfterUnregisteringLastProducingSubscriber()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var gameState = Mock.Of<IMatchState>(MockBehavior.Strict);

        var writer = Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict);

        var logger = new Mock<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(false);

        var removed = Mock.Of<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);

        var calls = 0;
        var replacement = new Mock<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);
        replacement.Setup(x => x.OnEvent(@event, gameState, writer)).Callback(() => calls++);

        var dispatcher = new MatchEventDispatcher(
            gameState,
            writer,
            logger.Object);
        dispatcher.Register(removed);

        // Act
        dispatcher.Unregister(removed);

        ((IProducingSubscriberDispatcher)dispatcher).Publish(@event);

        var exception = Record.Exception(() =>
            dispatcher.Unregister(removed));

        dispatcher.Register(replacement.Object);
        ((IProducingSubscriberDispatcher)dispatcher).Publish(@event);

        // Assert
        exception.Should().BeOfType<EngineException>();

        calls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot publish a null event to producing subscribers.")]
    [Trait("Category", "Unit")]
    public void CanNotPublishNullEventToProducingSubscribers()
    {
        // Arrange
        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            ((IProducingSubscriberDispatcher)dispatcher).Publish(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot publish to producing subscribers after disposal.")]
    [Trait("Category", "Unit")]
    public void CanNotPublishToProducingSubscribersAfterDispose()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));
        dispatcher.Register(Mock.Of<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict));

        dispatcher.Dispose();

        // Act
        var exception = Record.Exception(() =>
            ((IProducingSubscriberDispatcher)dispatcher).Publish(@event));

        // Assert
        exception.Should().BeOfType<ObjectDisposedException>();
    }

    [Fact(DisplayName = "Wraps a producing subscriber failure and stops delivery.")]
    [Trait("Category", "Unit")]
    public void CanPropagateProducingSubscriberFailure()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var gameState = Mock.Of<IMatchState>(MockBehavior.Strict);

        var writer = Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict);

        var logger = new Mock<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(false);

        var calls = 0;
        var first = new Mock<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);
        first.Setup(x => x.OnEvent(@event, gameState, writer))
            .Callback(() => calls++)
            .Throws<InvalidOperationException>();

        var dispatcher = new MatchEventDispatcher(
            gameState,
            writer,
            logger.Object);
        dispatcher.Register(first.Object);
        dispatcher.Register(Mock.Of<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            ((IProducingSubscriberDispatcher)dispatcher).Publish(@event));
        var cause = exception?.InnerException;

        // Assert
        exception.Should().BeOfType<EngineException>();
        cause.Should().BeOfType<InvalidOperationException>();
        calls.Should().Be(1);
    }

    [Fact(DisplayName = "Can log producing subscriber delivery when debug logging is enabled.")]
    [Trait("Category", "Unit")]
    public void CanLogProducingSubscriberDelivery()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var gameState = Mock.Of<IMatchState>(MockBehavior.Strict);

        var writer = Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict);

        var calls = 0;
        var subscriber = new Mock<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);
        subscriber.Setup(x => x.OnEvent(@event, gameState, writer))
            .Callback(() => calls++);

        var subscriberType = subscriber.Object.GetType().Name;
        var logCalls = 0;
        var logger = new Mock<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug))
            .Returns(true);
        logger.Setup(x => x.LogDebug(
                "System {SystemType} reacts on event {EventType}",
                subscriberType,
                nameof(MatchStartedEvent)))
            .Callback(() => logCalls++);

        var dispatcher = new MatchEventDispatcher(
            gameState,
            writer,
            logger.Object);
        dispatcher.Register(subscriber.Object);

        // Act
        ((IProducingSubscriberDispatcher)dispatcher).Publish(@event);

        // Assert
        calls.Should().Be(1);
        logCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot register a null consuming subscriber.")]
    [Trait("Category", "Unit")]
    public void CanNotRegisterNullConsumingSubscriber()
    {
        // Arrange
        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            dispatcher.Register<MatchStartedEvent>((IConsumingSubscriber<MatchStartedEvent>)null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot register a consuming subscriber after disposal.")]
    [Trait("Category", "Unit")]
    public void CanNotRegisterConsumingSubscriberAfterDispose()
    {
        // Arrange
        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));

        dispatcher.Dispose();

        // Act
        var exception = Record.Exception(() =>
            dispatcher.Register(
                Mock.Of<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ObjectDisposedException>();
    }

    [Fact(DisplayName = "Cannot unregister a null consuming subscriber.")]
    [Trait("Category", "Unit")]
    public void CanNotUnregisterNullConsumingSubscriber()
    {
        // Arrange
        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            dispatcher.Unregister<MatchStartedEvent>((IConsumingSubscriber<MatchStartedEvent>)null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot unregister a consuming subscriber after disposal.")]
    [Trait("Category", "Unit")]
    public void CanNotUnregisterConsumingSubscriberAfterDispose()
    {
        // Arrange
        var subscriber = Mock.Of<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);

        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));
        dispatcher.Register(subscriber);

        dispatcher.Dispose();

        // Act
        var exception = Record.Exception(() =>
            dispatcher.Unregister(subscriber));

        // Assert
        exception.Should().BeOfType<ObjectDisposedException>();
    }

    [Fact(DisplayName = "Cannot unregister a consuming subscriber for an unregistered event type.")]
    [Trait("Category", "Unit")]
    public void CanNotUnregisterUnknownConsumingEventType()
    {
        // Arrange
        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            dispatcher.Unregister(
                Mock.Of<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<EngineException>();
    }

    [Fact(DisplayName = "Can deliver to matching consuming event types and subscribers in registration order.")]
    [Trait("Category", "Unit")]
    public void CanPublishToConsumingSubscribersInOrder()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var gameState = Mock.Of<IMatchState>(MockBehavior.Strict);

        var logger = new Mock<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(false);

        var calls = new List<string>();

        var general = new Mock<IConsumingSubscriber<IMatchEvent>>(MockBehavior.Strict);
        general.Setup(x => x.OnEvent(@event, gameState))
            .Callback(() => calls.Add("general"));

        var first = new Mock<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);
        first.Setup(x => x.OnEvent(@event, gameState))
            .Callback(() => calls.Add("first"));

        var second = new Mock<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);
        second.Setup(x => x.OnEvent(@event, gameState))
            .Callback(() => calls.Add("second"));

        var dispatcher = new MatchEventDispatcher(
            gameState,
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            logger.Object);
        dispatcher.Register(general.Object);
        dispatcher.Register(first.Object);
        dispatcher.Register(Mock.Of<IConsumingSubscriber<TurnEndedEvent>>(MockBehavior.Strict));
        dispatcher.Register(second.Object);
        dispatcher.Register(Mock.Of<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict));

        // Act
        ((IConsumingSubscriberDispatcher)dispatcher).Publish(@event);

        // Assert
        calls.Should().Equal("general", "first", "second");
    }

    [Fact(DisplayName = "Can publish without consuming subscribers.")]
    [Trait("Category", "Unit")]
    public void CanPublishWithoutConsumingSubscribers()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));
        dispatcher.Register(Mock.Of<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            ((IConsumingSubscriberDispatcher)dispatcher).Publish(@event));

        // Assert
        exception.Should().BeNull();
    }

    [Fact(DisplayName = "Can unregister a consuming subscriber while retaining the others.")]
    [Trait("Category", "Unit")]
    public void CanUnregisterConsumingSubscriber()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var gameState = Mock.Of<IMatchState>(MockBehavior.Strict);

        var logger = new Mock<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(false);

        var removed = Mock.Of<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);

        var calls = 0;
        var remaining = new Mock<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);
        remaining.Setup(x => x.OnEvent(@event, gameState)).Callback(() => calls++);

        var dispatcher = new MatchEventDispatcher(
            gameState,
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            logger.Object);
        dispatcher.Register(removed);
        dispatcher.Register(remaining.Object);

        // Act
        dispatcher.Unregister(removed);

        ((IConsumingSubscriberDispatcher)dispatcher).Publish(@event);

        // Assert
        calls.Should().Be(1);
    }

    [Fact(DisplayName = "Can register again after unregistering the last consuming subscriber.")]
    [Trait("Category", "Unit")]
    public void CanRegisterAfterUnregisteringLastConsumingSubscriber()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var gameState = Mock.Of<IMatchState>(MockBehavior.Strict);

        var logger = new Mock<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(false);

        var removed = Mock.Of<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);

        var calls = 0;
        var replacement = new Mock<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);
        replacement.Setup(x => x.OnEvent(@event, gameState)).Callback(() => calls++);

        var dispatcher = new MatchEventDispatcher(
            gameState,
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            logger.Object);
        dispatcher.Register(removed);

        // Act
        dispatcher.Unregister(removed);

        ((IConsumingSubscriberDispatcher)dispatcher).Publish(@event);

        var exception = Record.Exception(() =>
            dispatcher.Unregister(removed));

        dispatcher.Register(replacement.Object);
        ((IConsumingSubscriberDispatcher)dispatcher).Publish(@event);

        // Assert
        exception.Should().BeOfType<EngineException>();

        calls.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot publish a null event to consuming subscribers.")]
    [Trait("Category", "Unit")]
    public void CanNotPublishNullEventToConsumingSubscribers()
    {
        // Arrange
        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            ((IConsumingSubscriberDispatcher)dispatcher).Publish(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot publish to consuming subscribers after disposal.")]
    [Trait("Category", "Unit")]
    public void CanNotPublishToConsumingSubscribersAfterDispose()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));
        dispatcher.Register(Mock.Of<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict));

        dispatcher.Dispose();

        // Act
        var exception = Record.Exception(() =>
            ((IConsumingSubscriberDispatcher)dispatcher).Publish(@event));

        // Assert
        exception.Should().BeOfType<ObjectDisposedException>();
    }

    [Fact(DisplayName = "Wraps a consuming subscriber failure and stops delivery.")]
    [Trait("Category", "Unit")]
    public void CanPropagateConsumingSubscriberFailure()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var gameState = Mock.Of<IMatchState>(MockBehavior.Strict);

        var logger = new Mock<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(false);

        var calls = 0;
        var first = new Mock<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);
        first.Setup(x => x.OnEvent(@event, gameState))
            .Callback(() => calls++)
            .Throws<InvalidOperationException>();

        var dispatcher = new MatchEventDispatcher(
            gameState,
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            logger.Object);
        dispatcher.Register(first.Object);
        dispatcher.Register(Mock.Of<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            ((IConsumingSubscriberDispatcher)dispatcher).Publish(@event));
        var cause = exception?.InnerException;

        // Assert
        exception.Should().BeOfType<EngineException>();
        cause.Should().BeOfType<InvalidOperationException>();
        calls.Should().Be(1);
    }

    [Fact(DisplayName = "Passes consuming subscriber argument failures through.")]
    [Trait("Category", "Unit")]
    public void PropagatesConsumingSubscriberArgumentFailure()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));
        var state = Mock.Of<IMatchState>(MockBehavior.Strict);

        var logger = new Mock<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug))
            .Returns(false);

        var subscriber = new Mock<IConsumingSubscriber<MatchStartedEvent>>(
            MockBehavior.Strict);
        subscriber.Setup(x => x.OnEvent(@event, state))
            .Throws<ArgumentNullException>();

        var dispatcher = new MatchEventDispatcher(
            state,
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            logger.Object);
        dispatcher.Register(subscriber.Object);

        // Act
        var exception = Record.Exception(() =>
            ((IConsumingSubscriberDispatcher)dispatcher).Publish(@event));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can log consuming subscriber delivery when debug logging is enabled.")]
    [Trait("Category", "Unit")]
    public void CanLogConsumingSubscriberDelivery()
    {
        // Arrange
        var @event = new MatchStartedEvent(new MatchId(Guid.NewGuid()));

        var gameState = Mock.Of<IMatchState>(MockBehavior.Strict);

        var calls = 0;
        var subscriber = new Mock<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict);
        subscriber.Setup(x => x.OnEvent(@event, gameState))
            .Callback(() => calls++);

        var subscriberType = subscriber.Object.GetType().Name;
        var logCalls = 0;
        var logger = new Mock<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug))
            .Returns(true);
        logger.Setup(x => x.LogDebug(
                "System {SystemType} applies {EventType}",
                subscriberType,
                nameof(MatchStartedEvent)))
            .Callback(() => logCalls++);

        var dispatcher = new MatchEventDispatcher(
            gameState,
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            logger.Object);
        dispatcher.Register(subscriber.Object);

        // Act
        ((IConsumingSubscriberDispatcher)dispatcher).Publish(@event);

        // Assert
        calls.Should().Be(1);
        logCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Can dispose more than once.")]
    [Trait("Category", "Unit")]
    public void CanDisposeMoreThanOnce()
    {
        // Arrange
        var dispatcher = new MatchEventDispatcher(
            Mock.Of<IMatchState>(MockBehavior.Strict),
            Mock.Of<IMatchEventBusWriter>(MockBehavior.Strict),
            Mock.Of<ICoreLogger<MatchEventDispatcher>>(MockBehavior.Strict));
        dispatcher.Register(Mock.Of<IProducingSubscriber<MatchStartedEvent>>(MockBehavior.Strict));
        dispatcher.Register(Mock.Of<IConsumingSubscriber<MatchStartedEvent>>(MockBehavior.Strict));

        dispatcher.Dispose();

        // Act
        var exception = Record.Exception(() =>
            dispatcher.Dispose());

        // Assert
        exception.Should().BeNull();
    }
}

