using Centuriin.CardGame.Core.Engine.Models.Engine.Results;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Engine.Results;

public sealed class RejectedResultTests
{
    [Theory(DisplayName = "Stores the version and positive reason code.")]
    [InlineData(0, 1)]
    [InlineData(7, 1207)]
    [InlineData(7, int.MaxValue)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(int value, int statusCode)
    {
        // Arrange
        var version = new MatchVersion(value);

        // Act
        var result = new RejectedResult(version, statusCode);

        // Assert
        result.MatchVersion.Should().Be(version);
        result.StatusCode.Should().Be(statusCode);
    }

    [Theory(DisplayName = "Requires a positive rejection code.")]
    [InlineData(0)]
    [InlineData(-1)]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithInvalidStatusCode(int statusCode)
    {
        // Act
        var exception = Record.Exception(() => new RejectedResult(default, statusCode));

        // Assert
        exception.Should().BeOfType<ArgumentOutOfRangeException>();
    }
}
