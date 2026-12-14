using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Templates;

public sealed class ZoneTemplateTests
{
    [Theory(DisplayName = "Can create a zone template with its components and scope.")]
    [InlineData(ZoneScope.None)]
    [InlineData(ZoneScope.Singleton)]
    [InlineData(ZoneScope.PerPlayer)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(ZoneScope scope)
    {
        // Arrange
        var id = new TemplateId(17);
        ComponentBase[] components =
        [
            new ZoneRoleComponent(ZoneRole.Deck),
            new HasPrimaryCards(6)
        ];

        // Act
        var template = new ZoneTemplate(id, components, scope);

        // Assert
        template.Id.Should().Be(id);
        template.Components.Should().BeEquivalentTo(
            components,
            options => options.PreferringRuntimeMemberTypes());
        template.Scope.Should().Be(scope);
    }
}
