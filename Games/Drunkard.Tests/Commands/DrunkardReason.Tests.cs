using Centuriin.CardGame.Core.Drunkard.Commands;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Commands;

public sealed class DrunkardReasonTests
{
    [Fact(DisplayName = "Keeps the published empty-hand reason code stable.")]
    [Trait("Category", "Unit")]
    public void HasStablePublicCode()
    {
        // Act
        var code = DrunkardReason.EMPTY_HAND;

        // Assert
        code.Should().Be(1000);
    }
}
