using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

public sealed class SlotTemplatesTests
{
    [Fact(DisplayName = "Defines the table and discard template IDs.")]
    [Trait("Category", "Unit")]
    public void CanResolveFixedTemplateIds()
    {
        // Act
        var table = SlotTemplates.Table;
        var discard = SlotTemplates.Discard;

        // Assert
        table.Should().Be(new TemplateId(55));
        discard.Should().Be(new TemplateId(56));
    }
}
