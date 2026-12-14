using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Observability.Logging;

public sealed class DebugLoggerTests
{
    [Fact(DisplayName = "Returns a shared logger instance for the same category.")]
    [Trait("Category", "Unit")]
    public void CanReuseInstanceForCategory()
    {
        // Arrange
        var instance = DebugLogger<FakeCategory>.Instance;

        // Act
        var nextInstance = DebugLogger<FakeCategory>.Instance;

        // Assert
        instance.Should().NotBeNull();
        nextInstance.Should().BeSameAs(instance);
    }

    [Theory(DisplayName = "Enables every engine log level.")]
    [InlineData(LogLevel.Trace)]
    [InlineData(LogLevel.Debug)]
    [InlineData(LogLevel.Information)]
    [InlineData(LogLevel.Warning)]
    [InlineData(LogLevel.Error)]
    [Trait("Category", "Unit")]
    public void CanEnableLogLevel(LogLevel level)
    {
        // Arrange
        var logger = DebugLogger<FakeCategory>.Instance;

        // Act
        var enabled = logger.IsEnabled(level);

        // Assert
        enabled.Should().BeTrue();
    }

    private sealed class FakeCategory
    {
    }
}
