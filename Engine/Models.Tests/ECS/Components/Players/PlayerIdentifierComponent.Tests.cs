using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Components.Players;

public sealed class PlayerIdentifierComponentTests
{
    [Fact(DisplayName = "Can store an external player identifier.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var id = new PlayerId(Guid.NewGuid());

        // Act
        var component = new PlayerIdentifierComponent(id);

        // Assert
        component.PlayerId.Should().Be(id);
    }

    [Fact(DisplayName = "Can identify the built-in system player.")]
    [Trait("Category", "Unit")]
    public void CanGetSystemIdentifier()
    {
        // Act
        var component = PlayerIdentifierComponent.System;

        // Assert
        component.PlayerId.Should().Be(PlayerId.System);
    }
}
