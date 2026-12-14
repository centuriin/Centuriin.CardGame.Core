using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Components.Zones;

public sealed class ZoneRoleComponentTests
{
    [Theory(DisplayName = "Can store the gameplay role of a zone.")]
    [InlineData(ZoneRole.None)]
    [InlineData(ZoneRole.Deck)]
    [InlineData(ZoneRole.Hand)]
    [InlineData(ZoneRole.Slot)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(ZoneRole role)
    {
        // Act
        var component = new ZoneRoleComponent(role);

        // Assert
        component.Role.Should().Be(role);
    }
}
