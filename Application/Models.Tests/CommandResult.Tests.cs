using Centuriin.CardGame.Core.Engine.Models;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Models.Tests;

public sealed class CommandResultTests
{
    [Theory(DisplayName = "Stores the command outcome and its match version.")]
    [InlineData(CommandStatus.Executed, 7)]
    [InlineData(CommandStatus.Rejected, 6)]
    [InlineData(CommandStatus.Prepared, 6)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(CommandStatus status, int value)
    {
        // Arrange
        var version = new MatchVersion(value);

        // Act
        var result = new CommandResult(status, version);

        // Assert
        result.Status.Should().Be(status);
        result.Version.Should().Be(version);
    }
}
