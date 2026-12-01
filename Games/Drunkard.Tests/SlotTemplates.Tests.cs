using Centuriin.CardGame.Core.Engine.ECS.Templates;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

public sealed class SlotTemplatesTests
{
    [Fact(DisplayName = "Can identify the fixed table and discard templates.")]
    [Trait("Category", "Unit")]
    public void CanResolveFixedTemplateIds()
    {
        // Act
        var table = SlotTemplates.Table;
        var discard = SlotTemplates.Discard;

        // Assert
        table.Should().Be(new TemplateId(4));
        discard.Should().Be(new TemplateId(5));
    }
}
