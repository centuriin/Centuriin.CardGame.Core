using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Engine;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests;

public sealed class MatchSnapshotLoaderTests
{
    [Fact(DisplayName = "Can be created with a snapshot context accessor.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var accessor = Mock.Of<IMatchContextAccessor<IMatchSnapshotContext>>(
            MockBehavior.Strict);

        // Act
        IMatchLoader loader = new MatchSnapshotLoader(accessor);

        // Assert
        loader.Should().BeOfType<MatchSnapshotLoader>();
    }

    [Fact(DisplayName = "Cannot be created without a snapshot context accessor.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutContextAccessor()
    {
        // Act
        var exception = Record.Exception(() => new MatchSnapshotLoader(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can load the snapshot associated with the match.")]
    [Trait("Category", "Unit")]
    public async Task CanLoadSnapshotAsync()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var token = TestContext.Current.CancellationToken;
        var snapshot = Mock.Of<IMatchSnapshot>(MockBehavior.Strict);
        var context = new MatchSnapshotContext(snapshot);

        var accessor = new Mock<IMatchContextAccessor<IMatchSnapshotContext>>(
            MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(matchId, token))
            .ReturnsAsync(context);

        var loaded = new List<IMatchSnapshot>();
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.Setup(x => x.LoadSnapshot(snapshot))
            .Callback<IMatchSnapshot>(loaded.Add);

        var loader = new MatchSnapshotLoader(accessor.Object);

        // Act
        await loader.LoadAsync(match.Object, token);

        // Assert
        loaded.Should().ContainSingle().Which.Should().BeSameAs(snapshot);
    }

    [Fact(DisplayName = "Cannot load a snapshot without a match.")]
    [Trait("Category", "Unit")]
    public async Task CanNotLoadWithoutMatchAsync()
    {
        // Arrange
        var accessor = Mock.Of<IMatchContextAccessor<IMatchSnapshotContext>>(
            MockBehavior.Strict);
        var loader = new MatchSnapshotLoader(accessor);
        var token = TestContext.Current.CancellationToken;

        // Act
        var exception = await Record.ExceptionAsync(() => loader.LoadAsync(null!, token));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot load a snapshot after cancellation.")]
    [Trait("Category", "Unit")]
    public async Task CanNotLoadAfterCancellationAsync()
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        cancellation.Cancel();

        var accessor = Mock.Of<IMatchContextAccessor<IMatchSnapshotContext>>(
            MockBehavior.Strict);
        var loader = new MatchSnapshotLoader(accessor);
        var match = Mock.Of<IMatch>(MockBehavior.Strict);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            loader.LoadAsync(match, cancellation.Token));

        // Assert
        exception.Should().BeOfType<OperationCanceledException>();
    }

    [Fact(DisplayName = "Can propagate a context failure without loading a snapshot.")]
    [Trait("Category", "Unit")]
    public async Task CanPropagateContextFailureAsync()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var token = TestContext.Current.CancellationToken;
        var match = Mock.Of<IMatch>(x => x.Id == matchId, MockBehavior.Strict);

        var accessor = new Mock<IMatchContextAccessor<IMatchSnapshotContext>>(
            MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(matchId, token))
            .ThrowsAsync(new KeyNotFoundException());

        var loader = new MatchSnapshotLoader(accessor.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            loader.LoadAsync(match, token));

        // Assert
        exception.Should().BeOfType<KeyNotFoundException>();
    }

    [Fact(DisplayName = "Propagates a failure while applying the loaded snapshot.")]
    [Trait("Category", "Unit")]
    public async Task CanPropagateSnapshotApplicationFailureAsync()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var token = TestContext.Current.CancellationToken;
        var snapshot = Mock.Of<IMatchSnapshot>(MockBehavior.Strict);
        var context = new MatchSnapshotContext(snapshot);

        var accessor = new Mock<IMatchContextAccessor<IMatchSnapshotContext>>(
            MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(matchId, token))
            .ReturnsAsync(context);

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.Setup(x => x.LoadSnapshot(snapshot))
            .Throws<NotSupportedException>();

        var loader = new MatchSnapshotLoader(accessor.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            loader.LoadAsync(match.Object, token));

        // Assert
        exception.Should().BeOfType<NotSupportedException>();
    }
}
