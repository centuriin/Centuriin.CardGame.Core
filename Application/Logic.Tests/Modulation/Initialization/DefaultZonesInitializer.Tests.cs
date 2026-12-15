using Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests.Modulation.Initialization;

public sealed class DefaultZonesInitializerTests
{
    [Fact(DisplayName = "Accepts a template repository and a zone entity factory.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var templates = Mock.Of<ITemplatesRepository>(MockBehavior.Strict);
        var factory = Mock.Of<IEntityFactory<Zone, ZoneTemplate>>(MockBehavior.Strict);

        // Act
        var initializer = new DefaultZonesInitializer(templates, factory);

        // Assert
        initializer.Should().NotBeNull();
    }

    [Fact(DisplayName = "Requires a template repository.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutTemplatesRepository()
    {
        // Arrange
        var factory = Mock.Of<IEntityFactory<Zone, ZoneTemplate>>(MockBehavior.Strict);

        // Act
        var exception = Record.Exception(() =>
            new DefaultZonesInitializer(null!, factory));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requires a zone entity factory.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutFactory()
    {
        // Arrange
        var templates = Mock.Of<ITemplatesRepository>(MockBehavior.Strict);

        // Act
        var exception = Record.Exception(() =>
            new DefaultZonesInitializer(templates, null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requests one deck and personal zones for participants only.")]
    [Trait("Category", "Unit")]
    public async Task RequestsZonesForParticipantsOnlyAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var gameTypeId = new GameTypeId(3);
        var first = new PlayerId(Guid.NewGuid());
        var second = new PlayerId(Guid.NewGuid());
        var settings = Mock.Of<IGameSettings>(MockBehavior.Strict);
        var description = new MatchDescription(
            new(Guid.NewGuid()),
            gameTypeId,
            settings,
            [first, second]);

        var bank = Player.System;
        var firstPlayer = new Player(
            new(1),
            [new PlayerRoleComponent(PlayerRole.Participant)]);
        var secondPlayer = new Player(
            new(2),
            [new PlayerRoleComponent(PlayerRole.Participant)]);
        var deck = new ZoneTemplate(
            new(1),
            [new ZoneRoleComponent(ZoneRole.Deck)],
            ZoneScope.Singleton);
        var hand = new ZoneTemplate(
            new(2),
            [new ZoneRoleComponent(ZoneRole.Hand)],
            ZoneScope.PerPlayer);
        var slot = new ZoneTemplate(
            new(3),
            [new ZoneRoleComponent(ZoneRole.Slot)],
            ZoneScope.PerPlayer);

        var createCalls = new List<IReadOnlyCollection<ZoneTemplate>>();
        var entityFactory = new Mock<IEntityFactory<Zone, ZoneTemplate>>(
            MockBehavior.Strict);
        entityFactory.Setup(x => x.Create(It.IsAny<IReadOnlyCollection<ZoneTemplate>>()))
            .Callback<IReadOnlyCollection<ZoneTemplate>>(createCalls.Add)
            .Returns([]);

        var templates = new Mock<ITemplatesRepository>(MockBehavior.Strict);
        templates.Setup(x => x.GetTemplatesAsync<ZoneTemplate>(gameTypeId, token))
            .ReturnsAsync([deck, hand, slot]);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([bank, firstPlayer, secondPlayer]);

        var context = new Mock<IReadOnlyInitialStateContext>(MockBehavior.Strict);
        context.SetupGet(x => x.Entities)
            .Returns(entities.Object);

        var initializer = new DefaultZonesInitializer(
            templates.Object,
            entityFactory.Object);

        // Act
        await initializer.InitializeAsync(description, context.Object, token);

        // Assert
        var requested = createCalls.Should().ContainSingle().Which;
        requested.Should().Equal(deck, hand, hand, slot, slot);
    }
}
