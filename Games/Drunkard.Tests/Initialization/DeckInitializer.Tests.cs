using Centuriin.CardGame.Core.Drunkard.Initialization;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Initialization;

public sealed class DeckInitializerTests
{
    [Fact(DisplayName = "Accepts a deck repository and a card entity factory.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var decks = Mock.Of<IDecksRepository>(MockBehavior.Strict);
        var factory = Mock.Of<IEntityFactory<Card, CardTemplate>>(MockBehavior.Strict);

        // Act
        var initializer = new DeckInitializer(decks, factory);

        // Assert
        initializer.Should().NotBeNull();
    }

    [Fact(DisplayName = "Requires a deck repository.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutDecksRepository()
    {
        // Arrange
        var factory = Mock.Of<IEntityFactory<Card, CardTemplate>>(MockBehavior.Strict);

        // Act
        var exception = Record.Exception(() => new DeckInitializer(null!, factory));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a card entity factory.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutFactory()
    {
        // Arrange
        var decks = Mock.Of<IDecksRepository>(MockBehavior.Strict);

        // Act
        var exception = Record.Exception(() => new DeckInitializer(decks, null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Theory(DisplayName = "Passes the selected deck templates to the card factory.")]
    [InlineData(DeckType.Deck36, 17, 36)]
    [InlineData(DeckType.Deck52, 1, 52)]
    [Trait("Category", "Unit")]
    public async Task RequestsSelectedDeckTemplatesAsync(
        DeckType deckType,
        int firstExpectedTemplateId,
        int expectedCount)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var gameTypeId = new GameTypeId(3);
        var description = new MatchDescription(
            new(Guid.NewGuid()),
            gameTypeId,
            new GameSettings(deckType),
            [new(Guid.NewGuid()), new(Guid.NewGuid())]);

        var bank = Player.System;
        var deck = new Zone(
            new(3),
            [new ZoneRoleComponent(ZoneRole.Deck), new OwnerComponent(bank.Id)]);
        var templates = CreateDeckTemplates();
        var expectedTemplateIds = Enumerable.Range(firstExpectedTemplateId, expectedCount)
            .Select(id => new TemplateId(id));

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Zone>())
            .Returns([deck]);
        entities.Setup(x => x.Get<Player>(bank.Id))
            .Returns(bank);

        var context = new Mock<IReadOnlyInitialStateContext>(MockBehavior.Strict);
        context.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var decks = new Mock<IDecksRepository>(MockBehavior.Strict);
        decks.Setup(x => x.GetDeckAsync(gameTypeId, PlayerId.System, token))
            .ReturnsAsync(templates);

        var createCalls = new List<IReadOnlyCollection<CardTemplate>>();
        var factory = new Mock<IEntityFactory<Card, CardTemplate>>(MockBehavior.Strict);
        factory.Setup(x => x.Create(It.IsAny<IReadOnlyCollection<CardTemplate>>()))
            .Callback<IReadOnlyCollection<CardTemplate>>(createCalls.Add)
            .Returns([]);

        var initializer = new DeckInitializer(decks.Object, factory.Object);

        // Act
        await initializer.InitializeAsync(description, context.Object, token);
        var requestedIds = createCalls.SelectMany(templates => templates)
            .Select(template => template.Id)
            .ToArray();

        // Assert
        createCalls.Should().ContainSingle();
        requestedIds.Should().BeEquivalentTo(expectedTemplateIds);
    }

    private static CardTemplate[] CreateDeckTemplates()
    {
        var suits = Enum.GetValues<CardSuit>();

        return Enum.GetValues<CardRank>()
            .SelectMany(rank => suits.Select(suit => (rank, suit)))
            .Select((card, index) => new CardTemplate(
                new(index + 1),
                [new RankComponent(card.rank), new SuitComponent(card.suit)]))
            .ToArray();
    }
}
