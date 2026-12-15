using Centuriin.CardGame.Core.Application.Logic.Modulation.Initialization;
using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Application.Models.Modulation.Initialization;
using Centuriin.CardGame.Core.Drunkard.Initialization;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

public sealed class GameModuleTests
{
    [Fact(DisplayName = "Creates the Drunkard module with both profiles.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var module = new GameModule();

        // Assert
        module.Key.Should().Be("drunkard");
        module.GameProfile.Should().BeOfType<GameProfile>();
        module.StartupProfile.Should().BeOfType<StartupProfile>();
    }

    [Fact(DisplayName = "Registers the Drunkard description factory once.")]
    [Trait("Category", "Unit")]
    public void RegistersDescriptionFactory()
    {
        // Arrange
        var calls = 0;
        var dependencies = new Mock<IConfigurableModuleDependencies>(
            MockBehavior.Strict);
        dependencies.Setup(x => x.AddMatchDescriptionFactory<MatchDescriptionFactory>())
            .Callback(() => calls++)
            .Returns(dependencies.Object);

        var module = new GameModule();

        // Act
        module.Configure(dependencies.Object);

        // Assert
        calls.Should().Be(1);
    }

    [Fact(DisplayName = "Requires module dependencies to configure registrations.")]
    [Trait("Category", "Unit")]
    public void CanNotConfigureWithoutDependencies()
    {
        // Arrange
        var module = new GameModule();

        // Act
        var exception = Record.Exception(() =>
            module.Configure((IConfigurableModuleDependencies)null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Registers the bank before zones and the deck after zones.")]
    [Trait("Category", "Unit")]
    public void RegistersInitializersInOrder()
    {
        // Arrange
        var calls = new List<Type>();
        var initializers = new Mock<IConfigurableEntityInitializers>(MockBehavior.Strict);
        initializers.Setup(x => x.Add<DefaultPlayersInitializer>())
            .Callback(() => calls.Add(typeof(DefaultPlayersInitializer)))
            .Returns(initializers.Object);
        initializers.Setup(x => x.Add<BankInitializer>())
            .Callback(() => calls.Add(typeof(BankInitializer)))
            .Returns(initializers.Object);
        initializers.Setup(x => x.Add<DefaultZonesInitializer>())
            .Callback(() => calls.Add(typeof(DefaultZonesInitializer)))
            .Returns(initializers.Object);
        initializers.Setup(x => x.Add<DeckInitializer>())
            .Callback(() => calls.Add(typeof(DeckInitializer)))
            .Returns(initializers.Object);

        var module = new GameModule();

        // Act
        module.Configure(initializers.Object);

        // Assert
        calls.Should().Equal(
            typeof(DefaultPlayersInitializer),
            typeof(BankInitializer),
            typeof(DefaultZonesInitializer),
            typeof(DeckInitializer));
    }

    [Fact(DisplayName = "Requires an initializer registry to configure the order.")]
    [Trait("Category", "Unit")]
    public void CanNotConfigureWithoutInitializers()
    {
        // Arrange
        var module = new GameModule();

        // Act
        var exception = Record.Exception(() =>
            module.Configure((IConfigurableEntityInitializers)null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }
}
