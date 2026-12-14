using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests;

public sealed class DefaultRandomProviderTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var exception = Record.Exception(() => new DefaultRandomProvider());

        // Assert
        exception.Should().BeNull();
    }

    [Fact(DisplayName = "Can pick random element from list.")]
    [Trait("Category", "Unit")]
    public void CanPickFromList()
    {
        // Arrange
        var provider = new DefaultRandomProvider();

        var list = new List<int> { 1, 5, 12, 145, 1000 };

        // Act
        var picked = provider.Pick(list);

        // Assert
        list.Should().Contain(picked);
    }

    [Fact(DisplayName = "Can pick the only element from a list.")]
    [Trait("Category", "Unit")]
    public void CanPickFromSingleElementList()
    {
        // Arrange
        int[] values = [5];

        var provider = new DefaultRandomProvider();

        // Act
        var picked = provider.Pick(values);

        // Assert
        picked.Should().Be(5);
    }

    [Fact(DisplayName = "Cannot pick from a null list.")]
    [Trait("Category", "Unit")]
    public void CanNotPickFromNullList()
    {
        // Arrange
        var provider = new DefaultRandomProvider();

        // Act
        var exception = Record.Exception(() => provider.Pick<int>(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Theory(DisplayName = "Can shuffle while preserving every element and the source.")]
    [InlineData(new int[] { })]
    [InlineData(new[] { 5 })]
    [InlineData(new[] { 1, 5, 5, 12, 145 })]
    [Trait("Category", "Unit")]
    public void CanShuffleEnumeration(int[] values)
    {
        // Arrange
        var source = values.ToList();

        var provider = new DefaultRandomProvider();

        // Act
        var shuffled = provider.Shuffle(source).ToArray();

        // Assert
        shuffled.Should().BeEquivalentTo(
            values,
            options => options.WithoutStrictOrdering());
        source.Should().Equal(values);
    }

    [Fact(DisplayName = "Cannot shuffle a null sequence.")]
    [Trait("Category", "Unit")]
    public void CanNotShuffleNullSequence()
    {
        // Arrange
        var provider = new DefaultRandomProvider();

        // Act
        var exception = Record.Exception(() => provider.Shuffle<int>(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
