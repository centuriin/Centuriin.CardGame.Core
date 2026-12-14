using System.ComponentModel;

using Centuriin.CardGame.Core.Engine.Models.Engine.State;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests.Engine.State;

public sealed class MatchStateTests
{
    [Fact(DisplayName = "Can be created with an empty entity collection and shared read-only views.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var automat = Mock.Of<ITurnAutomat>(MockBehavior.Strict);

        // Act
        var state = new MatchState(automat);

        // Assert
        state.Status.Should().Be(MatchStatus.Created);
        state.Entities.Should().BeEmpty();
        state.TurnAutomat.Should().BeSameAs(automat);
        ((IReadOnlyMatchState)state).TurnAutomat.Should().BeSameAs(automat);
        ((IReadOnlyMatchState)state).Entities.Should().BeSameAs(state.Entities);
    }

    [Fact(DisplayName = "Cannot be created without a turn controller.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutTurnAutomat()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchState(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Theory(DisplayName = "Can assign a defined match status.")]
    [InlineData(MatchStatus.None)]
    [InlineData(MatchStatus.Created)]
    [InlineData(MatchStatus.Running)]
    [InlineData(MatchStatus.Finished)]
    [InlineData(MatchStatus.Aborted)]
    [Trait("Category", "Unit")]
    public void CanChangeStatus(MatchStatus status)
    {
        // Arrange
        var state = new MatchState(Mock.Of<ITurnAutomat>(MockBehavior.Strict));

        // Act
        state.ChangeStatus(status);

        // Assert
        state.Status.Should().Be(status);
    }

    [Fact(DisplayName = "Cannot assign an undefined status or change the previous status on failure.")]
    [Trait("Category", "Unit")]
    public void CanNotChangeToUndefinedStatus()
    {
        // Arrange
        var state = new MatchState(Mock.Of<ITurnAutomat>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            state.ChangeStatus((MatchStatus)99));

        // Assert
        exception.Should().BeOfType<InvalidEnumArgumentException>();
        state.Status.Should().Be(MatchStatus.Created);
    }
}
