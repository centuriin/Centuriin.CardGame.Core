using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

public sealed class StartupProfileTests
{
    [Fact(DisplayName = "Creates a Drunkard startup profile.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var exception = Record.Exception(() => new StartupProfile());

        // Assert
        exception.Should().BeNull();
    }

    [Fact(DisplayName = "Supplies the standard deck for the system player.")]
    [Trait("Category", "Unit")]
    public void SuppliesStandardDeckForSystemPlayer()
    {
        // Arrange
        var expectedIds = Enumerable.Range(1, 52)
            .Select(id => new TemplateId(id));

        var profile = new StartupProfile();

        // Act
        var decks = profile.GetPlayerDecks()
            .Select(entry => (Player: entry.Key, TemplateIds: entry.Value
                .Select(template => template.Id)
                .ToArray()))
            .ToArray();

        // Assert
        var deck = decks.Should().ContainSingle().Which;
        deck.Player.Should().Be(PlayerId.System);
        deck.TemplateIds.Should().BeEquivalentTo(expectedIds);
    }
}
