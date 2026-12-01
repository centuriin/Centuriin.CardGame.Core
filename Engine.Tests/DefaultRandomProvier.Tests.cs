using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Tests;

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

    [Fact(DisplayName = "Can shuffle enumeration.")]
    [Trait("Category", "Unit")]
    public void CanShuffleEnumeration()
    {
        // Arrange
        var provider = new DefaultRandomProvider();

        var list = new List<int> { 1, 5, 12, 145, 1000 };

        // Act
        var shuffled = provider.Shuffle(list);

        // Assert
        shuffled.Should().BeEquivalentTo(list, opt => opt.WithoutStrictOrdering());
        shuffled.Should().NotBeEquivalentTo(list, opt => opt.WithStrictOrdering());
    }
}
