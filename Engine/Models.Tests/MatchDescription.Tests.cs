using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests;

public sealed class MatchDescriptionTests
{
    [Fact(DisplayName = "Can be created with the supplied identity, settings, and players.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());

        var settings = Mock.Of<IGameSettings>(MockBehavior.Strict);

        PlayerId[] players = [PlayerId.System, new(Guid.NewGuid())];

        // Act
        var description = new MatchDescription(
            matchId,
            new(1),
            settings,
            players);

        // Assert
        description.MatchId.Should().Be(matchId);
        description.GameTypeId.Should().Be(new GameTypeId(1));
        description.GameSettings.Should().BeSameAs(settings);
        description.PlayerIds.Should().Equal(players);
    }

    [Fact(DisplayName = "Cannot be created without match settings.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutSettings()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchDescription(
                new(Guid.NewGuid()),
                new(1),
                null!,
                []));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a player collection.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutPlayers()
    {
        // Act
        var exception = Record.Exception(() =>
            new MatchDescription(
                new(Guid.NewGuid()),
                new(1),
                Mock.Of<IGameSettings>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
