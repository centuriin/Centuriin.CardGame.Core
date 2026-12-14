using Centuriin.CardGame.Core.Engine.Models.Engine.Results;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Engine.Results;

public sealed class PreparedResultTests
{
    [Theory(DisplayName = "Can report the version at which an operation was prepared.")]
    [InlineData(0)]
    [InlineData(7)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(int value)
    {
        // Arrange
        var version = new MatchVersion(value);

        // Act
        IEngineResult result = new PreparedResult(version);

        // Assert
        result.MatchVersion.Should().Be(version);
    }
}
