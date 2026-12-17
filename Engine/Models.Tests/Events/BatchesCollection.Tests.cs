using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Events;

public sealed class BatchesCollectionTests
{
    [Theory(DisplayName = "Accepts empty, single, and consecutive batch lists.")]
    [InlineData(0)]
    [InlineData(1, 101)]
    [InlineData(2, 101, 102)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(int count, params int[] versions)
    {
        // Act
        var collection = new BatchesCollection(
            versions
                .Select(version => new MatchEventsBatch(new(version), []))
                .ToArray());

        // Assert
        collection.Count.Should().Be(count);
    }

    [Fact(DisplayName = "Requires a batch list.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutBatches()
    {
        // Act
        var exception = Record.Exception(() => new BatchesCollection(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Rejects a null batch in the list.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithNullBatch()
    {
        // Act
        var exception = Record.Exception(() => new BatchesCollection(
            [new MatchEventsBatch(new(101), []), null!]));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Theory(DisplayName = "Rejects reversed, duplicate, and gapped versions.")]
    [InlineData(102, 101)]
    [InlineData(101, 101)]
    [InlineData(101, 102, 104)]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithInvalidBatches(params int[] versions)
    {
        // Act
        var exception = Record.Exception(() => new BatchesCollection(
            versions
                .Select(version => new MatchEventsBatch(new(version), []))
                .ToArray()));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Enumerates the original batches in the supplied order.")]
    [Trait("Category", "Unit")]
    public void EnumeratesInSuppliedOrder()
    {
        // Arrange
        IMatchEventsBatch[] source =
        [
            new MatchEventsBatch(new(101), []),
            new MatchEventsBatch(new(102), []),
            new MatchEventsBatch(new(103), [])
        ];
        var collection = new BatchesCollection(source);

        // Act
        var enumerated = collection.ToArray();

        // Assert
        enumerated.Should().Equal(source);
    }

    [Fact(DisplayName = "Preserves batch order after changes to the source list.")]
    [Trait("Category", "Unit")]
    public void PreservesOrderAfterSourceChanges()
    {
        // Arrange
        var first = new MatchEventsBatch(new(101), []);
        var second = new MatchEventsBatch(new(102), []);
        var source = new List<IMatchEventsBatch> { first, second };
        var collection = new BatchesCollection(source);
        source.Reverse();
        source.Remove(first);

        // Act
        var enumerated = collection.ToArray();

        // Assert
        collection.Count.Should().Be(2);
        enumerated.Should().Equal(first, second);
    }
}
