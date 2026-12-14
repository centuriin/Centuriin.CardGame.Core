using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Templates;

public sealed class CardTemplateTests
{
    [Fact(DisplayName = "Can create a card template with its initial components.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var id = new TemplateId(17);
        ComponentBase[] components =
        [
            new RankComponent(CardRank.Ace),
            new SuitComponent(CardSuit.Hearts)
        ];

        // Act
        var template = new CardTemplate(id, components);

        // Assert
        template.Id.Should().Be(id);
        template.Components.Should().BeEquivalentTo(
            components,
            options => options.PreferringRuntimeMemberTypes());
    }

    [Fact(DisplayName = "Can create a card template without initial components.")]
    [Trait("Category", "Unit")]
    public void CanBeCreatedWithEmptyComponents()
    {
        // Arrange
        var id = new TemplateId(17);

        // Act
        var template = new CardTemplate(id, []);

        // Assert
        template.Id.Should().Be(id);
        template.Components.Should().BeEmpty();
    }
}
