using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Components.Cards;

public sealed class SuitComponentTests
{
    [Theory(DisplayName = "Can store the suit of a card.")]
    [InlineData(CardSuit.Clubs)]
    [InlineData(CardSuit.Hearts)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(CardSuit suit)
    {
        // Act
        var component = new SuitComponent(suit);

        // Assert
        component.Suit.Should().Be(suit);
    }
}
