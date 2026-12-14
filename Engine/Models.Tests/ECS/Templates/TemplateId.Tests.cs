using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Templates;

public sealed class TemplateIdTests
{
    [Fact(DisplayName = "Can retain a template identifier beyond the 32-bit range.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var id = new TemplateId(3_000_000_000L);

        // Assert
        id.Value.Should().Be(3_000_000_000L);
    }
}
