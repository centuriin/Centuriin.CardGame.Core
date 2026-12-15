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
        var profile = new StartupProfile();

        // Assert
        profile.Should().NotBeNull();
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
        var decks = profile.GetPlayerDecks();

        // Assert
        var deck = decks.Should().ContainSingle().Which;
        deck.Key.Should().Be(PlayerId.System);
        deck.Value.Select(template => template.Id)
            .Should()
            .BeEquivalentTo(expectedIds);
    }
}
