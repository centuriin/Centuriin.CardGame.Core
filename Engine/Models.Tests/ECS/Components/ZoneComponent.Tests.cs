using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Components;

public sealed class ZoneComponentTests
{
    [Fact(DisplayName = "Can store the identifier of the zone containing a card.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var id = new EntityId(9);

        // Act
        var component = new ZoneComponent(id);

        // Assert
        component.CurrentZoneId.Should().Be(id);
    }
}
