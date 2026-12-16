using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Entities;

public sealed class EntityIdTests
{
    [Fact(DisplayName = "Can allocate the first identifier after the reserved zero.")]
    [Trait("Category", "Unit")]
    public void CanIncrementDefaultIdentifier()
    {
        // Arrange
        var reserved = EntityId.Default;
        var next = reserved;

        // Act
        next++;

        // Assert
        reserved.Value.Should().Be(0);
        next.Value.Should().Be(1);
    }

    [Theory(DisplayName = "Can compare entity identifiers by their numeric values.")]
    [InlineData(2, 10, -1)]
    [InlineData(10, 10, 0)]
    [InlineData(10, 2, 1)]
    [Trait("Category", "Unit")]
    public void CanCompareIdentifiers(int firstValue, int secondValue, int expected)
    {
        // Arrange
        var first = new EntityId(firstValue);
        var second = new EntityId(secondValue);

        // Act
        var comparison = first.CompareTo(second);
        var sign = Math.Sign(comparison);

        // Assert
        sign.Should().Be(expected);
    }
}
