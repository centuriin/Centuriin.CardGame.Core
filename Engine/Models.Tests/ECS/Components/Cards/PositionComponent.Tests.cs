using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Components.Cards;

public sealed class PositionComponentTests
{
    [Theory(DisplayName = "Can retain a card's assigned position within its zone.")]
    [InlineData(0)]
    [InlineData(12)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(int position)
    {
        // Act
        var component = new PositionComponent(position);

        // Assert
        component.Position.Should().Be(position);
    }
}
