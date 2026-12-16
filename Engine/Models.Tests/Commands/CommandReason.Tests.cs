using Centuriin.CardGame.Core.Engine.Models.Commands;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Commands;

public sealed class CommandReasonTests
{
    [Fact(DisplayName = "Keeps the published shared reason codes stable.")]
    [Trait("Category", "Unit")]
    public void HasStablePublicCodes()
    {
        // Act
        int[] codes =
        [
            CommandReason.NONE,
            CommandReason.MATCH_NOT_STARTED,
            CommandReason.MATCH_FINISHED,
            CommandReason.MATCH_ABORTED,
            CommandReason.UNKNOWN_ACTOR,
            CommandReason.NOT_ACTIVE_PLAYER
        ];

        // Assert
        codes.Should().Equal(0, 1, 2, 3, 4, 5);
    }
}
