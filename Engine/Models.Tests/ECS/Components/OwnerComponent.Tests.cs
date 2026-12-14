using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Components;

public sealed class OwnerComponentTests
{
    [Theory(DisplayName = "Can store the owner entity identifier, including the bank.")]
    [InlineData(0)]
    [InlineData(7)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(int value)
    {
        // Arrange
        var id = new EntityId(value);

        // Act
        var component = new OwnerComponent(id);

        // Assert
        component.CurrentOwnerId.Should().Be(id);
    }

    [Fact(DisplayName = "Can copy an owner component with the same owner identifier.")]
    [Trait("Category", "Unit")]
    public void CanCopy()
    {
        // Arrange
        var id = new EntityId(7);
        var component = new OwnerComponent(id);

        // Act
        var copy = component.Copy();

        // Assert
        copy.Should().BeOfType<OwnerComponent>().Which.CurrentOwnerId.Should().Be(id);
        copy.Should().NotBeSameAs(component);
    }
}
