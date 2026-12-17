using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Engine;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests;

using ISnapshotAccessor =
    IMatchContextAccessor<MatchSnapshotContextRequest, MatchSnapshotContext>;

public sealed class MatchSnapshotLoaderTests
{
    [Fact(DisplayName = "Can be created with a snapshot context accessor.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var accessor = Mock.Of<ISnapshotAccessor>(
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
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var snapshot = new Mock<IMatchSnapshot>(MockBehavior.Strict);
        snapshot.SetupGet(x => x.MatchId)
            .Returns(matchId);

        var accessor = new Mock<ISnapshotAccessor>(
            MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchSnapshotContextRequest>(request =>
                    request.MatchId == matchId),
                token))
            .ReturnsAsync(new MatchSnapshotContext(snapshot.Object));

        var loaded = new List<IMatchSnapshot>();
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.Setup(x => x.LoadSnapshot(snapshot.Object))
            .Callback<IMatchSnapshot>(loaded.Add);

        var loader = new MatchSnapshotLoader(accessor.Object);

        // Act
        await loader.LoadAsync(match.Object, token);

        // Assert
        loaded.Should().ContainSingle().Which.Should().BeSameAs(snapshot.Object);
    }

    [Fact(DisplayName = "Cannot load a snapshot without a match.")]
    [Trait("Category", "Unit")]
    public async Task CanNotLoadWithoutMatchAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var loader = new MatchSnapshotLoader(
            Mock.Of<ISnapshotAccessor>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() => loader.LoadAsync(null!, token));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can propagate a context failure without loading a snapshot.")]
    [Trait("Category", "Unit")]
    public async Task CanPropagateContextFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());
        var match = Mock.Of<IMatch>(x => x.Id == matchId, MockBehavior.Strict);

        var accessor = new Mock<ISnapshotAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchSnapshotContextRequest>(request =>
                    request.MatchId == matchId),
                token))
            .Throws<KeyNotFoundException>();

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
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var snapshot = new Mock<IMatchSnapshot>(MockBehavior.Strict);
        snapshot.SetupGet(x => x.MatchId)
            .Returns(matchId);

        var accessor = new Mock<ISnapshotAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchSnapshotContextRequest>(request =>
                    request.MatchId == matchId),
                token))
            .ReturnsAsync(new MatchSnapshotContext(snapshot.Object));

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.SetupGet(x => x.Id)
            .Returns(matchId);
        match.Setup(x => x.LoadSnapshot(snapshot.Object))
            .Throws<NotSupportedException>();

        var loader = new MatchSnapshotLoader(accessor.Object);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            loader.LoadAsync(match.Object, token));

        // Assert
        exception.Should().BeOfType<NotSupportedException>();
    }
}
