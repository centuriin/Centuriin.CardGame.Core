using Centuriin.CardGame.Core.Engine.Models.Commands;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Commands;

public sealed class CommandResultTests
{
    [Theory(DisplayName = "Can report command success or failure at a match version.")]
    [InlineData(true, 7)]
    [InlineData(false, 0)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(bool isSuccess, int value)
    {
        // Arrange
        var version = new MatchVersion(value);

        // Act
        var result = new CommandResult(isSuccess, version);

        // Assert
        result.IsSuccess.Should().Be(isSuccess);
        result.Version.Should().Be(version);
    }
}
