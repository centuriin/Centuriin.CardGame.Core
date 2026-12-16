using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Commands.Rules;

public sealed class CommandValidationResultTests
{
    [Fact(DisplayName = "The default validation result passes without a reason.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var result = new CommandValidationResult();

        // Assert
        result.StatusCode.Should().Be(CommandReason.NONE);
        result.IsValid.Should().BeTrue();
    }

    [Fact(DisplayName = "Passed is the default validation result.")]
    [Trait("Category", "Unit")]
    public void PassedMatchesDefault()
    {
        // Act
        var result = CommandValidationResult.Passed;

        // Assert
        result.Should().Be(default(CommandValidationResult));
    }

    [Theory(DisplayName = "Any positive reason code rejects validation.")]
    [InlineData(1)]
    [InlineData(1207)]
    [InlineData(int.MaxValue)]
    [Trait("Category", "Unit")]
    public void CanReject(int statusCode)
    {
        // Act
        var result = CommandValidationResult.Rejected(statusCode);

        // Assert
        result.StatusCode.Should().Be(statusCode);
        result.IsValid.Should().BeFalse();
    }

    [Theory(DisplayName = "Rejection requires a positive reason code.")]
    [InlineData(0)]
    [InlineData(-1)]
    [Trait("Category", "Unit")]
    public void CanNotRejectWithInvalidStatusCode(int statusCode)
    {
        // Act
        var exception = Record.Exception(() =>
            CommandValidationResult.Rejected(statusCode));

        // Assert
        exception.Should().BeOfType<ArgumentOutOfRangeException>();
    }
}
