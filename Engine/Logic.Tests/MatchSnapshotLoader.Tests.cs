using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Profiles;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests;

public sealed class MatchSnapshotLoaderTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var loader = new MatchSnapshotLoader();

        // Assert
        loader.Should().NotBeNull();
    }

    [Fact(DisplayName = "Can load the snapshot supplied by the context.")]
    [Trait("Category", "Unit")]
    public void CanLoadSnapshot()
    {
        // Arrange
        var snapshot = new MatchSnapshot(
            new(Guid.NewGuid()),
            MatchStatus.Running,
            new(3),
            new(7),
            new([], []),
            []);
        var context = new MatchLoadingContext(Mock.Of<IGameProfile>(MockBehavior.Strict), snapshot);

        var loaded = new List<IMatchSnapshot>();
        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.Setup(x => x.LoadSnapshot(snapshot))
            .Callback<IMatchSnapshot>(loaded.Add);

        var loader = new MatchSnapshotLoader();

        // Act
        loader.Load(match.Object, context);

        // Assert
        loaded.Should().ContainSingle()
            .Which.Should().BeSameAs(snapshot);
    }

    [Fact(DisplayName = "Cannot load a snapshot without a match.")]
    [Trait("Category", "Unit")]
    public void CannotLoadWithoutMatch()
    {
        // Arrange
        var context = new MatchLoadingContext(
            Mock.Of<IGameProfile>(MockBehavior.Strict),
            new MatchSnapshot(new(Guid.NewGuid()), MatchStatus.Created, MatchVersion.Default, new(3), new([], []), []));
        var loader = new MatchSnapshotLoader();

        // Act
        var exception = Record.Exception(() => loader.Load(null!, context));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot load a snapshot without a context.")]
    [Trait("Category", "Unit")]
    public void CannotLoadWithoutContext()
    {
        // Arrange
        var loader = new MatchSnapshotLoader();

        // Act
        var exception = Record.Exception(() =>
            loader.Load(Mock.Of<IMatch>(MockBehavior.Strict), null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot complete loading when the match rejects the snapshot.")]
    [Trait("Category", "Unit")]
    public void CannotLoadWhenMatchRejectsSnapshot()
    {
        // Arrange
        var snapshot = new MatchSnapshot(
            new(Guid.NewGuid()),
            MatchStatus.Running,
            new(3),
            new(7),
            new([], []),
            []);
        var context = new MatchLoadingContext(Mock.Of<IGameProfile>(MockBehavior.Strict), snapshot);

        var match = new Mock<IMatch>(MockBehavior.Strict);
        match.Setup(x => x.LoadSnapshot(snapshot))
            .Throws<NotSupportedException>();

        var loader = new MatchSnapshotLoader();

        // Act
        var exception = Record.Exception(() => loader.Load(match.Object, context));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<NotSupportedException>();
    }
}
