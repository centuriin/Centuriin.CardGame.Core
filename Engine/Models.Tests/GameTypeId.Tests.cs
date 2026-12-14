using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests;

public sealed class GameTypeIdTests
{
    [Fact(DisplayName = "Can retain a registered game type identifier.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var id = new GameTypeId(17);

        // Assert
        id.Value.Should().Be(17);
    }
}
