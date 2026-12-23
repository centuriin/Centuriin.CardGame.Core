using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

using ILogger = ICoreLogger<MatchAbortedHandler>;

public sealed class MatchAbortedHandlerTests
{
    [Fact(DisplayName = "Accepts a session manager and logger.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var handler = new MatchAbortedHandler(
            Mock.Of<IMatchSessionManager>(MockBehavior.Strict),
            Mock.Of<ILogger>(MockBehavior.Strict));

        // Assert
        handler.Should().NotBeNull();
    }

    [Fact(DisplayName = "Requires a session manager.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutSessionManager()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchAbortedHandler(
                null!,
                Mock.Of<ILogger>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a logger.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutLogger()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchAbortedHandler(
                Mock.Of<IMatchSessionManager>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Finds and closes the aborted match's active session.")]
    [Trait("Category", "Unit")]
    public async Task ClosesActiveSessionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var calls = new List<string>();

        var manager = new Mock<IMatchSessionManager>(MockBehavior.Strict);
        manager.Setup(x => x.FindAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchSessionManager.FindAsync)))
            .ReturnsAsync(Mock.Of<IMatchSession>(MockBehavior.Strict));
        manager.Setup(x => x.CloseAsync(matchId, token))
            .Callback(() => calls.Add(nameof(IMatchSessionManager.CloseAsync)))
            .Returns(Task.CompletedTask);

        var logger = new Mock<ILogger>(MockBehavior.Strict);
        logger.Setup(x => x.LogDebug(It.IsAny<string>(), nameof(MatchAbortedEvent)));

        var handler = new MatchAbortedHandler(manager.Object, logger.Object);

        // Act
        await handler.HandleAsync(new MatchAbortedEvent(matchId, new(7)), token);

        // Assert
        calls.Should().Equal(
            nameof(IMatchSessionManager.FindAsync),
            nameof(IMatchSessionManager.CloseAsync));
    }

    [Fact(DisplayName = "Skips closing when the aborted match has no active session.")]
    [Trait("Category", "Unit")]
    public async Task SkipsClosingWithoutActiveSessionAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var findCalls = 0;

        var manager = new Mock<IMatchSessionManager>(MockBehavior.Strict);
        manager.Setup(x => x.FindAsync(matchId, token))
            .Callback(() => findCalls++)
            .ReturnsAsync((IMatchSession?)null);

        var logger = new Mock<ILogger>(MockBehavior.Strict);
        logger.Setup(x => x.LogDebug(It.IsAny<string>(), nameof(MatchAbortedEvent)));

        var handler = new MatchAbortedHandler(manager.Object, logger.Object);

        // Act
        await handler.HandleAsync(
            new MatchAbortedEvent(matchId, MatchVersion.Default),
            token);

        // Assert
        findCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Requires an abort event.")]
    [Trait("Category", "Unit")]
    public async Task RejectsMissingEventAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var handler = new MatchAbortedHandler(
            Mock.Of<IMatchSessionManager>(MockBehavior.Strict),
            Mock.Of<ILogger>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            handler.HandleAsync(null!, token));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
