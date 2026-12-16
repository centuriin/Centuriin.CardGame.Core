using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Entities.Cards;

public sealed class CardTests
{
    [Fact(DisplayName = "Creates a card with its identifier and no initial components.")]
    [Trait("Category", "Unit")]
    public void CanBeCreatedWithIdentifierOnly()
    {
        // Arrange
        var id = new EntityId(4);

        // Act
        var card = new Card(id);

        // Assert
        card.Id.Should().Be(id);
        card.Has<OwnerComponent>().Should().BeFalse();
    }

    [Fact(DisplayName = "Can create a card with its identifier and components.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var id = new EntityId(4);
        var owner = new OwnerComponent(new(2));

        // Act
        var card = new Card(id, [owner]);

        // Assert
        card.Id.Should().Be(id);
        card.Has<OwnerComponent>().Should().BeTrue();
        card.Get<OwnerComponent>().Should().BeSameAs(owner);
    }

    [Fact(DisplayName = "Cannot create a card with a null component collection.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutComponents()
    {
        // Act
        var exception = Record.Exception(() => new Card(new(4), null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot create a card with duplicate component types.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithDuplicateComponents()
    {
        // Arrange
        ComponentBase[] components =
        [
            new OwnerComponent(new(2)),
            new OwnerComponent(new(3))
        ];

        // Act
        var exception = Record.Exception(() => new Card(new(4), components));

        // Assert
        exception.Should().BeOfType<ArgumentException>();
    }

    [Fact(DisplayName = "Can copy a card with its identifier and component values.")]
    [Trait("Category", "Unit")]
    public void CanCopyCard()
    {
        // Arrange
        var owner = new OwnerComponent(new(2));
        var zone = new ZoneComponent(new(3));
        var card = new Card(new(4), [owner, zone]);

        // Act
        var copy = card.Copy();

        // Assert
        copy.Should().BeOfType<Card>();
        copy.Should().NotBeSameAs(card);
        copy.Id.Should().Be(card.Id);
        copy.Get<OwnerComponent>().Should().Be(owner).And.NotBeSameAs(owner);
        copy.Get<ZoneComponent>().Should().Be(zone).And.NotBeSameAs(zone);
    }

    [Fact(DisplayName = "Can edit a copied card independently of its source.")]
    [Trait("Category", "Unit")]
    public void CanEditCopyIndependently()
    {
        // Arrange
        var owner = new OwnerComponent(new(2));
        var zone = new ZoneComponent(new(3));
        var card = new Card(new(4), [owner, zone]);
        var replacement = new OwnerComponent(new(5));

        // Act
        var copy = card.Copy();
        var entities = new EntitiesCollection([copy]);
        entities.Get<Card>(copy.Id).Set(replacement).Remove<ZoneComponent>();

        // Assert
        copy.Get<OwnerComponent>().Should().Be(replacement);
        copy.Has<ZoneComponent>().Should().BeFalse();
        card.Get<OwnerComponent>().Should().Be(owner);
        card.Get<ZoneComponent>().Should().Be(zone);
    }

    [Fact(DisplayName = "Can copy a card with an independently editable component.")]
    [Trait("Category", "Unit")]
    public void CanCopyCardWithMutableComponent()
    {
        // Arrange
        var component = new FakeMutableComponent([7, 11]);
        var card = new Card(new(4), [component]);

        // Act
        var copy = card.Copy();
        component.Values.Add(13);

        // Assert
        copy.Get<FakeMutableComponent>().Values.Should().Equal(7, 11);
        card.Get<FakeMutableComponent>().Values.Should().Equal(7, 11, 13);
    }

    [Fact(DisplayName = "Can compare component values in any insertion order.")]
    [Trait("Category", "Unit")]
    public void CanMatchComponentValues()
    {
        // Arrange
        var first = new Card(
            new(4),
            [new OwnerComponent(new(1)), new ZoneComponent(new(2))]);
        var second = new Card(
            new(4),
            [new ZoneComponent(new(2)), new OwnerComponent(new(1))]);

        // Act
        var result = first.HasSameComponents(second);

        // Assert
        result.Should().BeTrue();
    }

    [Fact(DisplayName = "Cannot match entities with different identifiers.")]
    [Trait("Category", "Unit")]
    public void CanNotMatchDifferentIdentifiers()
    {
        // Arrange
        var first = new Card(new(4), [new OwnerComponent(new(1))]);
        var second = new Card(new(5), [new OwnerComponent(new(1))]);

        // Act
        var result = first.HasSameComponents(second);

        // Assert
        result.Should().BeFalse();
    }

    [Fact(DisplayName = "Cannot match different concrete entity types.")]
    [Trait("Category", "Unit")]
    public void CanNotMatchDifferentTypes()
    {
        // Arrange
        var card = new Card(new(4), [new OwnerComponent(new(1))]);
        var zone = new Zone(new(4), [new OwnerComponent(new(1))]);

        // Act
        var result = card.HasSameComponents(zone);

        // Assert
        result.Should().BeFalse();
    }

    [Fact(DisplayName = "Cannot match entities with different component values.")]
    [Trait("Category", "Unit")]
    public void CanNotMatchDifferentComponentValues()
    {
        // Arrange
        var first = new Card(new(4), [new OwnerComponent(new(1))]);
        var second = new Card(new(4), [new OwnerComponent(new(2))]);

        // Act
        var result = first.HasSameComponents(second);

        // Assert
        result.Should().BeFalse();
    }

    [Fact(DisplayName = "Cannot match component sets when one has an extra component.")]
    [Trait("Category", "Unit")]
    public void CanNotMatchWithExtraComponent()
    {
        // Arrange
        var first = new Card(new(4), [new OwnerComponent(new(1))]);
        var second = new Card(
            new(4),
            [new OwnerComponent(new(1)), new ZoneComponent(new(2))]);

        // Act
        var firstMatchesSecond = first.HasSameComponents(second);
        var secondMatchesFirst = second.HasSameComponents(first);

        // Assert
        firstMatchesSecond.Should().BeFalse();
        secondMatchesFirst.Should().BeFalse();
    }

    [Fact(DisplayName = "Cannot compare components with a null entity.")]
    [Trait("Category", "Unit")]
    public void CanNotCompareWithNull()
    {
        // Arrange
        var card = new Card(new(4));

        // Act
        var exception = Record.Exception(() => card.HasSameComponents(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Theory(DisplayName = "Can compare card identity independently of component values.")]
    [InlineData(1, 1, true)]
    [InlineData(1, 2, false)]
    [Trait("Category", "Unit")]
    public void CanCompareByIdentifier(int firstId, int secondId, bool expected)
    {
        // Arrange
        var first = new Card(new(firstId), [new OwnerComponent(new(3))]);

        var second = new Card(new(secondId), [new OwnerComponent(new(4))]);

        // Act
        var typedEquality = first.Equals(second);
        var objectEquality = first.Equals((object)second);

        // Assert
        typedEquality.Should().Be(expected);
        objectEquality.Should().Be(expected);
    }

    [Fact(DisplayName = "Cannot compare equal to null or an unrelated object.")]
    [Trait("Category", "Unit")]
    public void CanNotEqualNullOrUnrelatedObject()
    {
        // Arrange
        var entity = new Card(new(1));

        // Act
        var unrelatedEquality = entity.Equals(new object());
        var nullEquality = entity.Equals((Card?)null);

        // Assert
        nullEquality.Should().BeFalse();
        unrelatedEquality.Should().BeFalse();
    }

    [Fact(DisplayName = "Can use equal entities as the same hash set identity.")]
    [Trait("Category", "Unit")]
    public void CanUseEntityIdentityInHashSet()
    {
        // Arrange
        var first = new Card(new(1));

        var second = new Card(new(1), [new OwnerComponent(new(2))]);

        // Act
        var entities = new HashSet<Card> { first, second };
        var firstHash = first.GetHashCode();
        var secondHash = second.GetHashCode();

        // Assert
        entities.Should().ContainSingle();
        firstHash.Should().Be(secondHash);
    }

    private sealed record FakeMutableComponent(List<int> Values) : ComponentBase
    {
        private FakeMutableComponent(FakeMutableComponent original) : base(original)
        {
            Values = [.. original.Values];
        }
    }
}
