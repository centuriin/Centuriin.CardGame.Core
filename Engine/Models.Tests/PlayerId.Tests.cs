using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests;

public sealed class PlayerIdTests
{
    [Fact(DisplayName = "Can retain an external player identifier.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var value = Guid.NewGuid();

        // Act
        var id = new PlayerId(value);

        // Assert
        id.Value.Should().Be(value);
    }

    [Fact(DisplayName = "Can expose the reserved system player identifier.")]
    [Trait("Category", "Unit")]
    public void CanGetSystemIdentifier()
    {
        // Arrange
        var expected = Guid.Parse("00000000-0000-7000-8000-000000000000");

        // Act
        var id = PlayerId.System;

        // Assert
        id.Value.Should().Be(expected);
    }
}
