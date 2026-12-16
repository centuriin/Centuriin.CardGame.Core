using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests;

public sealed class MatchVersionTests
{
    [Theory(DisplayName = "Can create a non-negative match version.")]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(int.MaxValue)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(int value)
    {
        // Act
        var version = new MatchVersion(value);

        // Assert
        version.Value.Should().Be(value);
    }

    [Theory(DisplayName = "Cannot create a negative match version.")]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithNegativeValue(int value)
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchVersion(value));

        // Assert
        exception.Should().BeOfType<ArgumentOutOfRangeException>();
    }

    [Fact(DisplayName = "Can increment a match version without mutating a copied value.")]
    [Trait("Category", "Unit")]
    public void CanIncrementVersion()
    {
        // Arrange
        var version = MatchVersion.Default;

        var previous = version;

        // Act
        version++;

        // Assert
        previous.Value.Should().Be(0);
        version.Value.Should().Be(1);
    }

    [Fact(DisplayName = "Cannot increment beyond the maximum supported match version.")]
    [Trait("Category", "Unit")]
    public void CanNotIncrementBeyondMaximumVersion()
    {
        // Arrange
        var version = new MatchVersion(int.MaxValue);

        // Act
        var exception = Record.Exception(() =>
            version++);

        // Assert
        exception.Should().BeOfType<ArgumentOutOfRangeException>();
        version.Value.Should().Be(int.MaxValue);
    }

    [Theory(DisplayName = "Can compare match versions by their numeric values.")]
    [InlineData(1, 2, -1)]
    [InlineData(2, 2, 0)]
    [InlineData(3, 2, 1)]
    [Trait("Category", "Unit")]
    public void CanCompareVersions(int firstValue, int secondValue, int expected)
    {
        // Arrange
        var first = new MatchVersion(firstValue);
        var second = new MatchVersion(secondValue);

        // Act
        var comparison = first.CompareTo(second);
        var sign = Math.Sign(comparison);
        var greater = first > second;
        var greaterOrEqual = first >= second;
        var less = first < second;
        var lessOrEqual = first <= second;

        // Assert
        sign.Should().Be(expected);
        greater.Should().Be(expected > 0);
        greaterOrEqual.Should().Be(expected >= 0);
        less.Should().Be(expected < 0);
        lessOrEqual.Should().Be(expected <= 0);
    }
}
