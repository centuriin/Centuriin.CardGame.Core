using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Models.Tests;

public sealed class DefaultCardTemplatesRegistryTests
{
    [Fact(DisplayName = "Can provide one standard card of each suit and rank.")]
    [Trait("Category", "Unit")]
    public void CanProvideStandardDeck()
    {
        // Arrange
        var ranks = Enum.GetValues<CardRank>();
        var suits = Enum.GetValues<CardSuit>();
        var expected = suits.SelectMany(suit => ranks.Select(rank => (suit, rank)));

        // Act
        var templates = DefaultCardTemplatesRegistry.Templates52;
        var cards = templates.Values.Select(GetSuitAndRank).ToArray();

        // Assert
        templates.Should().HaveCount(52);
        cards.Should().BeEquivalentTo(expected);
        templates.Should().OnlyContain(entry => entry.Key == entry.Value.Id);
        templates.Values.Should().OnlyContain(template => template.Components.Count == 2);
    }

    [Fact(DisplayName = "Can provide a 36-card deck with ranks from six through ace.")]
    [Trait("Category", "Unit")]
    public void CanProvideShortDeck()
    {
        // Arrange
        CardRank[] ranks =
        [
            CardRank.Six, CardRank.Seven, CardRank.Eight, CardRank.Nine, CardRank.Ten,
            CardRank.Jack, CardRank.Queen, CardRank.King, CardRank.Ace
        ];
        var suits = Enum.GetValues<CardSuit>();
        var expected = suits.SelectMany(suit => ranks.Select(rank => (suit, rank)));
        var expectedById = DefaultCardTemplatesRegistry.Templates52
            .Select(entry => (entry.Key, Card: GetSuitAndRank(entry.Value)))
            .Where(entry => ranks.Contains(entry.Card.Rank))
            .ToDictionary(entry => entry.Key, entry => entry.Card);

        // Act
        var templates = DefaultCardTemplatesRegistry.Templates36;
        var cards = templates.ToDictionary(
            entry => entry.Key,
            entry => GetSuitAndRank(entry.Value));

        // Assert
        templates.Should().HaveCount(36);
        cards.Values.Should().BeEquivalentTo(expected);
        cards.Should().BeEquivalentTo(expectedById);
        templates.Should().OnlyContain(entry => entry.Key == entry.Value.Id);
    }

    private static (CardSuit Suit, CardRank Rank) GetSuitAndRank(CardTemplate template)
    {
        var suit = template.Components.OfType<SuitComponent>().Single().Suit;
        var rank = template.Components.OfType<RankComponent>().Single().Rank;

        return (suit, rank);
    }
}
