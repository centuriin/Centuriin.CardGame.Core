using System.ComponentModel;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

public sealed class GameSettingsTests
{
    [Theory(DisplayName = "Stores the selected deck type.")]
    [InlineData(DeckType.Deck36)]
    [InlineData(DeckType.Deck52)]
    [Trait("Category", "Unit")]
    public void CanBeCreated(DeckType deckType)
    {
        // Act
        var settings = new GameSettings(deckType);

        // Assert
        settings.DeckType.Should().Be(deckType);
    }

    [Theory(DisplayName = "Rejects deck values outside the supported choices.")]
    [InlineData(DeckType.None)]
    [InlineData((DeckType)100)]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithInvalidDeckType(DeckType deckType)
    {
        // Act
        var exception = Record.Exception(() => new GameSettings(deckType));

        // Assert
        exception.Should().BeOfType<InvalidEnumArgumentException>();
    }
}
