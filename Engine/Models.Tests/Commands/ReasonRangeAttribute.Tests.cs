using Centuriin.CardGame.Core.Engine.Models.Commands;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Commands;

public sealed class ReasonRangeAttributeTests
{
    [Fact(DisplayName = "Stores both inclusive reason range bounds.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var attribute = new ReasonRangeAttribute(1000, 2000);

        // Assert
        attribute.First.Should().Be(1000);
        attribute.Last.Should().Be(2000);
    }
}
