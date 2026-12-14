using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Engine;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Context;

public sealed class MatchSnapshotContextTests
{
    [Fact(DisplayName = "Exposes the supplied snapshot and its match identifier.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var snapshot = new Mock<IMatchSnapshot>(MockBehavior.Strict);
        snapshot.SetupGet(x => x.MatchId)
            .Returns(matchId);

        // Act
        var context = new MatchSnapshotContext(snapshot.Object);

        // Assert
        context.Snapshot.Should().BeSameAs(snapshot.Object);
        context.MatchId.Should().Be(matchId);
    }

    [Fact(DisplayName = "Cannot be created without a snapshot.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutSnapshot()
    {
        // Act
        var exception = Record.Exception(() => new MatchSnapshotContext(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
