using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests;

public sealed class MatchIdTests
{
    [Fact(DisplayName = "Can retain the identifier of an individual match.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var value = Guid.NewGuid();

        // Act
        var id = new MatchId(value);

        // Assert
        id.Value.Should().Be(value);
    }
}
