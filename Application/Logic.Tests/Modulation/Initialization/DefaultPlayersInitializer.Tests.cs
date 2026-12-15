using Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Application.Logic.Tests.Modulation.Initialization;

public sealed class DefaultPlayersInitializerTests
{
    [Fact(DisplayName = "Accepts a player entity factory.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Arrange
        var factory = Mock.Of<IEntityFactory<Player, PlayerTemplate>>(
            MockBehavior.Strict);

        // Act
        var initializer = new DefaultPlayersInitializer(factory);

        // Assert
        initializer.Should().NotBeNull();
    }

    [Fact(DisplayName = "Requires a player entity factory.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutFactory()
    {
        // Act
        var exception = Record.Exception(() => new DefaultPlayersInitializer(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Requests one participant template per player in order.")]
    [Trait("Category", "Unit")]
    public async Task RequestsParticipantTemplatesInDescriptionOrderAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var first = new PlayerId(Guid.NewGuid());
        var second = new PlayerId(Guid.NewGuid());
        var settings = Mock.Of<IGameSettings>(MockBehavior.Strict);
        var description = new MatchDescription(
            new(Guid.NewGuid()),
            new(3),
            settings,
            [first, second]);

        var createCalls = new List<IReadOnlyCollection<PlayerTemplate>>();
        var factory = new Mock<IEntityFactory<Player, PlayerTemplate>>(
            MockBehavior.Strict);
        factory.Setup(x => x.Create(It.IsAny<IReadOnlyCollection<PlayerTemplate>>()))
            .Callback<IReadOnlyCollection<PlayerTemplate>>(createCalls.Add)
            .Returns([]);

        var context = Mock.Of<IReadOnlyInitialStateContext>(MockBehavior.Strict);

        var initializer = new DefaultPlayersInitializer(factory.Object);

        // Act
        await initializer.InitializeAsync(description, context, token);

        // Assert
        createCalls.Should().HaveCount(2);
        var firstTemplate = createCalls[0].Should().ContainSingle().Which;
        var secondTemplate = createCalls[1].Should().ContainSingle().Which;
        firstTemplate.Components.Should().Contain(new PlayerIdentifierComponent(first));
        firstTemplate.Components.Should().Contain(
            new PlayerRoleComponent(PlayerRole.Participant));
        secondTemplate.Components.Should().Contain(
            new PlayerIdentifierComponent(second));
        secondTemplate.Components.Should().Contain(
            new PlayerRoleComponent(PlayerRole.Participant));
    }
}
