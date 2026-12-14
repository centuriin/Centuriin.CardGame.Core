using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Components.Cards;

public sealed class RankComponentTests
{
    [Theory(DisplayName = "Can store the rank of a card.")]
    [InlineData(CardRank.Two)]
    [InlineData(CardRank.Ace)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(CardRank rank)
    {
        // Act
        var component = new RankComponent(rank);

        // Assert
        component.Rank.Should().Be(rank);
    }
}
