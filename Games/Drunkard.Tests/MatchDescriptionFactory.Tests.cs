using Centuriin.CardGame.Core.Engine.Models;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

public sealed class MatchDescriptionFactoryTests
{
    [Fact(DisplayName = "Creates a Drunkard match description factory.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var exception = Record.Exception(() => new MatchDescriptionFactory());

        // Assert
        exception.Should().BeNull();
    }

    [Theory(DisplayName = "Accepts each deck type with two ordered participants.")]
    [InlineData(DeckType.Deck36)]
    [InlineData(DeckType.Deck52)]
    [Trait("Category", "Unit")]
    public void AcceptsSupportedDeckWithTwoPlayers(DeckType deckType)
    {
        // Arrange
        var matchId = new MatchId(Guid.NewGuid());
        var gameTypeId = new GameTypeId(3);
        var settings = new GameSettings(deckType);
        PlayerId[] players = [new(Guid.NewGuid()), new(Guid.NewGuid())];

        var factory = new MatchDescriptionFactory();

        // Act
        var description = factory.Create(matchId, gameTypeId, settings, players);

        // Assert
        description.MatchId.Should().Be(matchId);
        description.GameTypeId.Should().Be(gameTypeId);
        description.GameSettings.Should().BeSameAs(settings);
        description.PlayerIds.Should().Equal(players);
    }

    [Fact(DisplayName = "Rejects missing settings.")]
    [Trait("Category", "Unit")]
    public void RejectsMissingSettings()
    {
        // Arrange
        PlayerId[] players = [new(Guid.NewGuid()), new(Guid.NewGuid())];

        var factory = new MatchDescriptionFactory();

        // Act
        var exception = Record.Exception(() =>
            factory.Create(new(Guid.NewGuid()), new(3), null!, players));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Rejects missing players.")]
    [Trait("Category", "Unit")]
    public void RejectsMissingPlayers()
    {
        // Arrange
        var settings = new GameSettings(DeckType.Deck36);

        var factory = new MatchDescriptionFactory();

        // Act
        var exception = Record.Exception(() =>
            factory.Create(new(Guid.NewGuid()), new(3), settings, null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Rejects settings from another game.")]
    [Trait("Category", "Unit")]
    public void RejectsForeignSettings()
    {
        // Arrange
        var settings = Mock.Of<IGameSettings>(MockBehavior.Strict);
        PlayerId[] players = [new(Guid.NewGuid()), new(Guid.NewGuid())];

        var factory = new MatchDescriptionFactory();

        // Act
        var exception = Record.Exception(() =>
            factory.Create(new(Guid.NewGuid()), new(3), settings, players));

        // Assert
        exception.Should().BeOfType<ArgumentException>();
    }

    [Theory(DisplayName = "Rejects unsupported participant counts.")]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [Trait("Category", "Unit")]
    public void RejectsUnsupportedNumberOfPlayers(int playerCount)
    {
        // Arrange
        var settings = new GameSettings(DeckType.Deck36);
        var players = Enumerable.Range(0, playerCount)
            .Select(_ => new PlayerId(Guid.NewGuid()))
            .ToArray();

        var factory = new MatchDescriptionFactory();

        // Act
        var exception = Record.Exception(() =>
            factory.Create(new(Guid.NewGuid()), new(3), settings, players));

        // Assert
        exception.Should().BeOfType<ArgumentException>();
    }

    [Fact(DisplayName = "Rejects repeated participant IDs even with two entries.")]
    [Trait("Category", "Unit")]
    public void RejectsDuplicatePlayers()
    {
        // Arrange
        var settings = new GameSettings(DeckType.Deck36);
        var player = new PlayerId(Guid.NewGuid());

        var factory = new MatchDescriptionFactory();

        // Act
        var exception = Record.Exception(() =>
            factory.Create(new(Guid.NewGuid()), new(3), settings, [player, player]));

        // Assert
        exception.Should().BeOfType<ArgumentException>();
    }

    [Theory(DisplayName = "Rejects the system ID in a participant list.")]
    [MemberData(nameof(SystemPlayerLists))]
    [Trait("Category", "Unit")]
    public void RejectsSystemPlayer(PlayerId[] players)
    {
        // Arrange
        var settings = new GameSettings(DeckType.Deck36);

        var factory = new MatchDescriptionFactory();

        // Act
        var exception = Record.Exception(() =>
            factory.Create(new(Guid.NewGuid()), new(3), settings, players));

        // Assert
        exception.Should().BeOfType<ArgumentException>();
    }

    public static TheoryData<PlayerId[]> SystemPlayerLists()
    {
        var first = new PlayerId(Guid.NewGuid());
        var second = new PlayerId(Guid.NewGuid());

        return new()
        {
            { [PlayerId.System, first] },
            { [PlayerId.System, first, second] }
        };
    }
}
