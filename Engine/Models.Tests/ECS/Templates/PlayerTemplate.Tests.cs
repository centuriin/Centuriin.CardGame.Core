using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Templates;

public sealed class PlayerTemplateTests
{
    [Fact(DisplayName = "Can create a player template with custom initial components.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var id = new TemplateId(17);
        ComponentBase[] components =
        [
            new PlayerRoleComponent(PlayerRole.Bank),
            new PlayerIdentifierComponent(PlayerId.System)
        ];

        // Act
        var template = new PlayerTemplate(id, components);

        // Assert
        template.Id.Should().Be(id);
        template.Components.Should().BeEquivalentTo(
            components,
            options => options.PreferringRuntimeMemberTypes());
    }

    [Fact(DisplayName = "Can create a default template for an external participant.")]
    [Trait("Category", "Unit")]
    public void CanCreateDefaultParticipantTemplate()
    {
        // Arrange
        var playerId = new PlayerId(Guid.NewGuid());
        ComponentBase[] components =
        [
            new PlayerIdentifierComponent(playerId),
            new PlayerRoleComponent(PlayerRole.Participant)
        ];

        // Act
        var template = PlayerTemplate.CreateDefault(playerId);

        // Assert
        template.Components.Should().BeEquivalentTo(
            components,
            options => options.PreferringRuntimeMemberTypes());
    }
}
