using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Models.Tests;

public sealed class CommandResultTests
{
    [Theory(DisplayName = "Stores a consistent outcome, match version, and reason.")]
    [InlineData(CommandStatus.Executed, 7, CommandReason.NONE)]
    [InlineData(CommandStatus.Prepared, 6, CommandReason.NONE)]
    [InlineData(CommandStatus.Rejected, 6, CommandReason.UNKNOWN_ACTOR)]
    [InlineData(CommandStatus.Rejected, 6, 1207)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(CommandStatus status, int value, int statusCode)
    {
        // Arrange
        var version = new MatchVersion(value);

        // Act
        var result = new CommandResult(status, version, statusCode);

        // Assert
        result.Status.Should().Be(status);
        result.Version.Should().Be(version);
        result.StatusCode.Should().Be(statusCode);
    }

    [Fact(DisplayName = "Requires a defined command status.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithInvalidStatus()
    {
        // Act
        var exception = Record.Exception(() =>
            new CommandResult((CommandStatus)123, default));

        // Assert
        exception.Should().BeOfType<ArgumentOutOfRangeException>();
    }

    [Theory(DisplayName = "Requires the reason code to match the command outcome.")]
    [InlineData(CommandStatus.Executed, -1)]
    [InlineData(CommandStatus.Executed, 1)]
    [InlineData(CommandStatus.Prepared, -1)]
    [InlineData(CommandStatus.Prepared, 1)]
    [InlineData(CommandStatus.Rejected, -1)]
    [InlineData(CommandStatus.Rejected, CommandReason.NONE)]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithInvalidStatusCode(CommandStatus status, int statusCode)
    {
        // Act
        var exception = Record.Exception(() =>
            new CommandResult(status, default, statusCode));

        // Assert
        exception.Should().BeOfType<ArgumentOutOfRangeException>();
    }
}
