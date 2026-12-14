using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Components.Players;

public sealed class PlayerRoleComponentTests
{
    [Theory(DisplayName = "Can store individual and combined player roles.")]
    [InlineData(PlayerRole.None)]
    [InlineData(PlayerRole.Bank)]
    [InlineData(PlayerRole.Participant)]
    [InlineData(PlayerRole.Bank | PlayerRole.Participant)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(PlayerRole role)
    {
        // Act
        var component = new PlayerRoleComponent(role);

        // Assert
        component.Role.Should().Be(role);
    }
}
