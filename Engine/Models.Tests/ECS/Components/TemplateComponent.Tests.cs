using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Components;

public sealed class TemplateComponentTests
{
    [Fact(DisplayName = "Can store the source template identifier.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var id = new TemplateId(17);

        // Act
        var component = new TemplateComponent(id);

        // Assert
        component.TemplateId.Should().Be(id);
    }
}
