using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Entities.Zones;

public sealed class ZoneTests
{
    [Fact(DisplayName = "Creates a zone with its identifier and no initial components.")]
    [Trait("Category", "Unit")]
    public void CanBeCreatedWithIdentifierOnly()
    {
        // Arrange
        var id = new EntityId(4);

        // Act
        var zone = new Zone(id);

        // Assert
        zone.Id.Should().Be(id);
        zone.Has<OwnerComponent>().Should().BeFalse();
    }

    [Fact(DisplayName = "Creates a zone with its identifier and supplied components.")]
    [Trait("Category", "Unit")]
    public void CanBeCreatedWithComponents()
    {
        // Arrange
        var id = new EntityId(4);
        var owner = new OwnerComponent(new(2));

        // Act
        var zone = new Zone(id, [owner]);

        // Assert
        zone.Id.Should().Be(id);
        zone.Get<OwnerComponent>().Should().BeSameAs(owner);
    }

    [Fact(DisplayName = "Rejects a null component collection when creating a zone.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutComponents()
    {
        // Act
        var exception = Record.Exception(() => new Zone(new(4), null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Rejects duplicate component types when creating a zone.")]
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
        var exception = Record.Exception(() => new Zone(new(4), components));

        // Assert
        exception.Should().BeOfType<ArgumentException>();
    }

    [Theory(DisplayName = "Can compare zone identity independently of component values.")]
    [InlineData(1, 1, true)]
    [InlineData(1, 2, false)]
    [Trait("Category", "Unit")]
    public void CanCompareByIdentifier(int firstId, int secondId, bool expected)
    {
        // Arrange
        var first = new Zone(new(firstId), [new OwnerComponent(new(3))]);

        var second = new Zone(new(secondId), [new OwnerComponent(new(4))]);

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
        var entity = new Zone(new(1));

        // Act
        var unrelatedEquality = entity.Equals(new object());
        var nullEquality = entity.Equals((Zone?)null);

        // Assert
        nullEquality.Should().BeFalse();
        unrelatedEquality.Should().BeFalse();
    }

    [Fact(DisplayName = "Can use equal entities as the same hash set identity.")]
    [Trait("Category", "Unit")]
    public void CanUseEntityIdentityInHashSet()
    {
        // Arrange
        var first = new Zone(new(1));

        var second = new Zone(new(1), [new OwnerComponent(new(2))]);

        // Act
        var entities = new HashSet<Zone> { first, second };
        var firstHash = first.GetHashCode();
        var secondHash = second.GetHashCode();

        // Assert
        entities.Should().ContainSingle();
        firstHash.Should().Be(secondHash);
    }

}
