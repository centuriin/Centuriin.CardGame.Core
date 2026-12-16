using Centuriin.CardGame.Core.Drunkard.Initialization;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Initialization;

public sealed class BankInitializerTests
{
    [Fact(DisplayName = "Creates a bank initializer.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var exception = Record.Exception(() => new BankInitializer());

        // Assert
        exception.Should().BeNull();
    }

    [Fact(DisplayName = "Creates one system bank for a description of two players.")]
    [Trait("Category", "Unit")]
    public async Task CreatesOneSystemBankAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var settings = new GameSettings(DeckType.Deck36);
        var description = new MatchDescription(
            new(Guid.NewGuid()),
            new(3),
            settings,
            [new(Guid.NewGuid()), new(Guid.NewGuid())]);

        var context = Mock.Of<IReadOnlyInitialStateContext>(MockBehavior.Strict);

        var initializer = new BankInitializer();

        // Act
        var result = await initializer.InitializeAsync(description, context, token);

        // Assert
        var entity = result.Should().ContainSingle().Which;
        var bank = entity.Should().BeOfType<Player>().Which;
        bank.Get<PlayerIdentifierComponent>().PlayerId.Should().Be(PlayerId.System);
        bank.Get<PlayerRoleComponent>().Role.Should().Be(PlayerRole.Bank);
    }
}
