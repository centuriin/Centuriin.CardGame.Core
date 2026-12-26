using System.Collections.Immutable;

using Centuriin.CardGame.Core.Engine.Logic.Commands;
using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Logic.Profiles.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Profiles;
using Centuriin.CardGame.Core.Engine.Models.Profiles.Commands;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Profiles.Commands;

public sealed class GameCommandValidatorLoaderTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var loader = new GameCommandValidatorLoader(
            Mock.Of<ICommandRuleFactory>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Assert
        loader.Should().NotBeNull();
    }

    [Fact(DisplayName = "Cannot be created without a command rule factory.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutRuleFactory()
    {
        // Act
        var exception = Record.Exception(() =>
            new GameCommandValidatorLoader(
                null!,
                Mock.Of<ICommandValidator>(MockBehavior.Strict)));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a command validator.")]
    [Trait("Category", "Unit")]
    public void CannotBeCreatedWithoutValidator()
    {
        // Act
        var exception = Record.Exception(() =>
            new GameCommandValidatorLoader(
                Mock.Of<ICommandRuleFactory>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Can load configured rules for the command type.")]
    [Trait("Category", "Unit")]
    public void CanLoadCommandValidations()
    {
        // Arrange
        var expectedRule = Mock.Of<ICommandRule<ICommand>>(MockBehavior.Strict);

        var configureCalls = 0;
        var profile = new Mock<IGameProfile>(MockBehavior.Strict);
        profile.Setup(x => x.Configure(It.IsAny<IConfigurableCommandValidator>()))
            .Callback<IConfigurableCommandValidator>(builder =>
            {
                configureCalls++;
                builder.AddGeneralRule<ICommandRule<ICommand>>();
                builder.AddValidation<ICommand>();
            });

        var factoryCalls = 0;
        var factory = new Mock<ICommandRuleFactory>(MockBehavior.Strict);
        factory.Setup(x => x.Create<ICommandRule<ICommand>>())
            .Callback(() => factoryCalls++)
            .Returns(expectedRule);

        ImmutableList<ICommandRule>? capturedRules = null;
        var registrationCalls = 0;
        var validator = new Mock<ICommandValidator>(MockBehavior.Strict);
        validator.Setup(x => x.AddValidation(
                typeof(ICommand),
                It.IsAny<ImmutableList<ICommandRule>>()))
            .Callback<Type, ImmutableList<ICommandRule>>((_, rules) =>
            {
                registrationCalls++;
                capturedRules = rules;
            });

        var context = new MatchLoadingContext(
            profile.Object,
            new MatchSnapshot(new(Guid.NewGuid()), MatchStatus.Created, MatchVersion.Default, new(3), new([], []), []));
        var loader = new GameCommandValidatorLoader(factory.Object, validator.Object);

        // Act
        loader.Load(Mock.Of<IMatch>(MockBehavior.Strict), context);

        // Assert
        configureCalls.Should().Be(1);
        registrationCalls.Should().Be(1);
        factoryCalls.Should().Be(1);
        capturedRules.Should().Equal(expectedRule);
    }

    [Fact(DisplayName = "Cannot load without a match.")]
    [Trait("Category", "Unit")]
    public void CannotLoadWithoutMatch()
    {
        // Arrange
        var context = new MatchLoadingContext(
            Mock.Of<IGameProfile>(MockBehavior.Strict),
            new MatchSnapshot(new(Guid.NewGuid()), MatchStatus.Created, MatchVersion.Default, new(3), new([], []), []));
        var loader = new GameCommandValidatorLoader(
            Mock.Of<ICommandRuleFactory>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() => loader.Load(null!, context));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot load without a context.")]
    [Trait("Category", "Unit")]
    public void CannotLoadWithoutContext()
    {
        // Arrange
        var loader = new GameCommandValidatorLoader(
            Mock.Of<ICommandRuleFactory>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            loader.Load(Mock.Of<IMatch>(MockBehavior.Strict), null!));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot create rules when profile configuration fails.")]
    [Trait("Category", "Unit")]
    public void CannotLoadWhenProfileConfigurationFails()
    {
        // Arrange
        var failure = new InvalidOperationException("Profile configuration failed.");

        var profile = new Mock<IGameProfile>(MockBehavior.Strict);
        profile.Setup(x => x.Configure(It.IsAny<IConfigurableCommandValidator>()))
            .Throws(failure);

        var context = new MatchLoadingContext(
            profile.Object,
            new MatchSnapshot(new(Guid.NewGuid()), MatchStatus.Created, MatchVersion.Default, new(3), new([], []), []));
        var loader = new GameCommandValidatorLoader(
            Mock.Of<ICommandRuleFactory>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            loader.Load(Mock.Of<IMatch>(MockBehavior.Strict), context));

        // Assert
        exception.Should().NotBeNull()
            .And.BeOfType<InvalidOperationException>()
            .Which.Should().BeSameAs(failure);
    }
}
