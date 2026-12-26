using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Profiles;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Context;

public sealed class MatchLoadingContextTests
{
    [Fact(DisplayName = "Can be created with a profile and a snapshot.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var profile = Mock.Of<IGameProfile>(MockBehavior.Strict);
        var snapshot = new MatchSnapshot(matchId, MatchStatus.Running, new(4), new(9), new([], []), []);

        // Act
        var context = new MatchLoadingContext(profile, snapshot);

        // Assert
        context.Profile.Should().BeSameAs(profile);
        context.Snapshot.Should().BeSameAs(snapshot);
        context.MatchId.Should().Be(matchId);
    }

    [Fact(DisplayName = "Cannot be created without a profile.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutProfile()
    {
        // Arrange
        var snapshot = new MatchSnapshot(
            new(Guid.NewGuid()),
            MatchStatus.Created,
            MatchVersion.Default,
            new(3),
            new([], []),
            []);

        // Act
        var exception = Record.Exception(() => new MatchLoadingContext(null!, snapshot));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a snapshot.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutSnapshot()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchLoadingContext(Mock.Of<IGameProfile>(MockBehavior.Strict), null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }
}
