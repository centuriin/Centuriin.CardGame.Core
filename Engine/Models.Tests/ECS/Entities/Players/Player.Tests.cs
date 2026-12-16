using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Entities.Players;

public sealed class PlayerTests
{
    [Fact(DisplayName = "Creates a player with its identifier and no components.")]
    [Trait("Category", "Unit")]
    public void CanBeCreatedWithIdentifierOnly()
    {
        // Arrange
        var id = new EntityId(4);

        // Act
        var player = new Player(id);

        // Assert
        player.Id.Should().Be(id);
        player.Has<PlayerIdentifierComponent>().Should().BeFalse();
    }

    [Fact(DisplayName = "Creates a player with its identifier and supplied components.")]
    [Trait("Category", "Unit")]
    public void CanBeCreatedWithComponents()
    {
        // Arrange
        var id = new EntityId(4);
        var owner = new OwnerComponent(new(2));

        // Act
        var player = new Player(id, [owner]);

        // Assert
        player.Id.Should().Be(id);
        player.Get<OwnerComponent>().Should().BeSameAs(owner);
    }

    [Fact(DisplayName = "Rejects a null component collection when creating a player.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutComponents()
    {
        // Act
        var exception = Record.Exception(() => new Player(new(4), null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Rejects duplicate component types when creating a player.")]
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
        var exception = Record.Exception(() => new Player(new(4), components));

        // Assert
        exception.Should().BeOfType<ArgumentException>();
    }

    [Theory(DisplayName = "Can compare player identity independently of component values.")]
    [InlineData(1, 1, true)]
    [InlineData(1, 2, false)]
    [Trait("Category", "Unit")]
    public void CanCompareByIdentifier(int firstId, int secondId, bool expected)
    {
        // Arrange
        var first = new Player(new(firstId), [new OwnerComponent(new(3))]);

        var second = new Player(new(secondId), [new OwnerComponent(new(4))]);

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
        var entity = new Player(new(1));

        // Act
        var unrelatedEquality = entity.Equals(new object());
        var nullEquality = entity.Equals((Player?)null);

        // Assert
        nullEquality.Should().BeFalse();
        unrelatedEquality.Should().BeFalse();
    }

    [Fact(DisplayName = "Can use equal entities as the same hash set identity.")]
    [Trait("Category", "Unit")]
    public void CanUseEntityIdentityInHashSet()
    {
        // Arrange
        var first = new Player(new(1));

        var second = new Player(new(1), [new OwnerComponent(new(2))]);

        // Act
        var entities = new HashSet<Player> { first, second };
        var firstHash = first.GetHashCode();
        var secondHash = second.GetHashCode();

        // Assert
        entities.Should().ContainSingle();
        firstHash.Should().Be(secondHash);
    }

    [Fact(DisplayName = "Can create independent system player entities with the bank role.")]
    [Trait("Category", "Unit")]
    public void CanCreateSystemPlayer()
    {
        // Act
        var first = Player.System;
        var second = Player.System;

        // Assert
        first.Id.Should().Be(EntityId.Default);
        first.Get<PlayerIdentifierComponent>().PlayerId.Should().Be(PlayerId.System);
        first.Get<PlayerRoleComponent>().Role.Should().Be(PlayerRole.Bank);
        first.Should().NotBeSameAs(second);
    }

}
