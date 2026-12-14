using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.ECS.Components.Zones;

public sealed class HasPrimaryCardsTests
{
    [Theory(DisplayName = "Can store the number of cards dealt to a zone at startup.")]
    [InlineData(0)]
    [InlineData(6)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(int count)
    {
        // Act
        var component = new HasPrimaryCards(count);

        // Assert
        component.Count.Should().Be(count);
    }
}
