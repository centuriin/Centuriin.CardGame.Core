using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Models.Tests.Events;

public sealed class MatchCommandDeclinedEventTests
{
    [Fact(DisplayName = "Stores the match, version, original command, and reason.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var version = new MatchVersion(7);
        var command = Mock.Of<ICommand>(MockBehavior.Strict);

        // Act
        var notification = new MatchCommandDeclinedEvent(matchId, version, command, 1207);

        // Assert
        notification.MatchId.Should().Be(matchId);
        notification.MatchVersion.Should().Be(version);
        notification.Command.Should().BeSameAs(command);
        notification.StatusCode.Should().Be(1207);
    }

    [Fact(DisplayName = "Requires the original command.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutCommand()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchCommandDeclinedEvent(default, default, null!, 1207));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Theory(DisplayName = "Requires a positive rejection reason.")]
    [InlineData(0)]
    [InlineData(-1)]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithInvalidStatusCode(int statusCode)
    {
        // Act
        var exception = Record.Exception(() => new MatchCommandDeclinedEvent(
            default,
            default,
            Mock.Of<ICommand>(MockBehavior.Strict),
            statusCode));

        // Assert
        exception.Should().BeOfType<ArgumentOutOfRangeException>();
    }
}
