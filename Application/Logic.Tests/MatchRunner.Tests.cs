using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests;

public sealed class MatchRunnerTests
{
    [Fact(DisplayName = "Accepts a sessions cache and a session factory.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var runner = new MatchRunner(
            Mock.Of<IMatchSessionsCache>(MockBehavior.Strict),
            Mock.Of<IMatchSessionFactory>(MockBehavior.Strict));

        // Assert
        runner.Should().NotBeNull();
    }

    [Fact(DisplayName = "Requires a sessions cache.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutSessionsCache()
    {
        // Act
        var exception = Record.Exception(() => 
            new MatchRunner(
                null!,
                Mock.Of<IMatchSessionFactory>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a session factory.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutSessionFactory()
    {
        // Act
        var exception = Record.Exception(() => 
            new MatchRunner(
                Mock.Of<IMatchSessionsCache>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Starts a created match once after empty history.")]
    [Trait("Category", "Unit")]
    public async Task StartsCreatedMatchAfterEmptyHistoryAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var description = new MatchDescription(
            new(Guid.NewGuid()),
            new(1),
            Mock.Of<IGameSettings>(MockBehavior.Strict),
            []);

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(MatchStatus.Created);

        var calls = new List<string>();
        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Callback(() => calls.Add(nameof(IMatchSession.SynchronizeAsync)))
            .Returns(Task.CompletedTask);
        session.SetupGet(x => x.State)
            .Returns(state.Object);
        session.Setup(x => x.StartAsync(token))
            .Callback(() => calls.Add(nameof(IMatchSession.StartAsync)))
            .Returns(Task.CompletedTask);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(description, token))
            .Callback(() => calls.Add(nameof(IMatchSessionFactory.CreateAsync)))
            .ReturnsAsync(session.Object);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(description.MatchId, token))
            .Callback(() => calls.Add(nameof(IMatchSessionsCache.FindAsync)))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));
        cache.Setup(x => x.AddAsync(session.Object, token))
            .Callback(() => calls.Add(nameof(IMatchSessionsCache.AddAsync)))
            .Returns(ValueTask.CompletedTask);

        var runner = new MatchRunner(cache.Object, factory.Object);

        // Act
        var opened = await runner.RunGameAsync(description, token);

        // Assert
        opened.Should().BeSameAs(session.Object);
        calls.Should().Equal(
            nameof(IMatchSessionsCache.FindAsync),
            nameof(IMatchSessionFactory.CreateAsync),
            nameof(IMatchSession.SynchronizeAsync),
            nameof(IMatchSessionsCache.AddAsync),
            nameof(IMatchSession.StartAsync));
    }

    [Theory(DisplayName = "Skips starting a running or finished match after replay.")]
    [InlineData(MatchStatus.Running)]
    [InlineData(MatchStatus.Finished)]
    [Trait("Category", "Unit")]
    public async Task SkipsStartAfterRestoringHistoryAsync(MatchStatus restoredStatus)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var description = new MatchDescription(
            new(Guid.NewGuid()),
            new(1),
            Mock.Of<IGameSettings>(MockBehavior.Strict),
            []);
        var status = MatchStatus.Created;

        var state = new Mock<IReadOnlyMatchState>(MockBehavior.Strict);
        state.SetupGet(x => x.Status)
            .Returns(() => status);

        var calls = new List<string>();
        var session = new Mock<IMatchSession>(MockBehavior.Strict);
        session.Setup(x => x.SynchronizeAsync(token))
            .Callback(() =>
            {
                calls.Add(nameof(IMatchSession.SynchronizeAsync));
                status = restoredStatus;
            })
            .Returns(Task.CompletedTask);
        session.SetupGet(x => x.State)
            .Returns(state.Object);

        var factory = new Mock<IMatchSessionFactory>(MockBehavior.Strict);
        factory.Setup(x => x.CreateAsync(description, token))
            .Callback(() => calls.Add(nameof(IMatchSessionFactory.CreateAsync)))
            .ReturnsAsync(session.Object);

        var cache = new Mock<IMatchSessionsCache>(MockBehavior.Strict);
        cache.Setup(x => x.FindAsync(description.MatchId, token))
            .Callback(() => calls.Add(nameof(IMatchSessionsCache.FindAsync)))
            .Returns(ValueTask.FromResult<IMatchSession?>(null));
        cache.Setup(x => x.AddAsync(session.Object, token))
            .Callback(() => calls.Add(nameof(IMatchSessionsCache.AddAsync)))
            .Returns(ValueTask.CompletedTask);

        var runner = new MatchRunner(cache.Object, factory.Object);

        // Act
        var opened = await runner.RunGameAsync(description, token);

        // Assert
        opened.Should().BeSameAs(session.Object);
        calls.Should().Equal(
            nameof(IMatchSessionsCache.FindAsync),
            nameof(IMatchSessionFactory.CreateAsync),
            nameof(IMatchSession.SynchronizeAsync),
            nameof(IMatchSessionsCache.AddAsync));
    }
}
