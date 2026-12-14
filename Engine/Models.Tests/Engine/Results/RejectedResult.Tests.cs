using Centuriin.CardGame.Core.Engine.Models.Engine.Results;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Engine.Results;

public sealed class RejectedResultTests
{
    [Theory(DisplayName = "Can report a rejection at the unchanged match version.")]
    [InlineData(0)]
    [InlineData(7)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(int value)
    {
        // Arrange
        var version = new MatchVersion(value);

        // Act
        IEngineResult result = new RejectedResult(version);

        // Assert
        result.MatchVersion.Should().Be(version);
    }
}
