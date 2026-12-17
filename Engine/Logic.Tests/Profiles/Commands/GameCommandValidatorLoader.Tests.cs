using System.Collections.Immutable;

using Centuriin.CardGame.Core.Engine.Logic.Commands;
using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.Profiles.Commands;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Profiles;
using Centuriin.CardGame.Core.Engine.Models.Profiles.Commands;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Profiles.Commands;

using ProfileAccessor =
    IMatchContextAccessor<MatchGameProfileContextRequest, MatchGameProfileContext>;

public sealed class GameCommandValidatorLoaderTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var exception = Record.Exception(() =>
            new GameCommandValidatorLoader(
                Mock.Of<ProfileAccessor>(MockBehavior.Strict),
                Mock.Of<ICommandRuleFactory>(MockBehavior.Strict),
                Mock.Of<ICommandValidator>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeNull();
    }

    [Fact(DisplayName = "Cannot be created without a profile context accessor.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutContextAccessor()
    {
        // Act
        var exception = Record.Exception(() =>
            new GameCommandValidatorLoader(
                null!,
                Mock.Of<ICommandRuleFactory>(MockBehavior.Strict),
                Mock.Of<ICommandValidator>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a command rule factory.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutRuleFactory()
    {
        // Act
        var exception = Record.Exception(() =>
            new GameCommandValidatorLoader(
                Mock.Of<ProfileAccessor>(MockBehavior.Strict),
                null!,
                Mock.Of<ICommandValidator>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without a command validator.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutValidator()
    {
        // Act
        var exception = Record.Exception(() =>
            new GameCommandValidatorLoader(
                Mock.Of<ProfileAccessor>(MockBehavior.Strict),
                Mock.Of<ICommandRuleFactory>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Registers configured rules for the command type.")]
    [Trait("Category", "Unit")]
    public async Task CanLoadCommandValidationsAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var expectedRule = Mock.Of<ICommandRule<ICommand>>(MockBehavior.Strict);

        var profile = new Mock<IGameProfile>(MockBehavior.Strict);
        profile.Setup(x => x.Configure(It.IsAny<IConfigurableCommandValidator>()))
            .Callback<IConfigurableCommandValidator>(builder =>
            {
                builder.AddGeneralRule<ICommandRule<ICommand>>();
                builder.AddValidation<ICommand>();
            });

        var accessor = new Mock<ProfileAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchGameProfileContextRequest>(request =>
                    request.MatchId == matchId),
                token))
            .ReturnsAsync(new MatchGameProfileContext(matchId, profile.Object));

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

        var loader = new GameCommandValidatorLoader(
            accessor.Object,
            factory.Object,
            validator.Object);

        // Act
        await loader.LoadAsync(
            Mock.Of<IMatch>(x => x.Id == matchId, MockBehavior.Strict),
            token);

        // Assert
        registrationCalls.Should().Be(1);
        factoryCalls.Should().Be(1);
        capturedRules.Should().Equal(expectedRule);
    }

    [Fact(DisplayName = "Skips command validation loading after cancellation.")]
    [Trait("Category", "Unit")]
    public async Task CanNotLoadAfterCancellationAsync()
    {
        // Arrange
        var token = new CancellationToken(canceled: true);

        var loader = new GameCommandValidatorLoader(
            Mock.Of<ProfileAccessor>(MockBehavior.Strict),
            Mock.Of<ICommandRuleFactory>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            loader.LoadAsync(Mock.Of<IMatch>(MockBehavior.Strict), token));

        // Assert
        exception.Should().BeOfType<OperationCanceledException>();
    }

    [Fact(DisplayName = "Propagates profile errors before creating rules.")]
    [Trait("Category", "Unit")]
    public async Task CanPropagateProfileFailureAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;

        var matchId = new MatchId(Guid.NewGuid());

        var accessor = new Mock<ProfileAccessor>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(
                It.Is<MatchGameProfileContextRequest>(request =>
                    request.MatchId == matchId),
                token))
            .Throws<InvalidOperationException>();

        var loader = new GameCommandValidatorLoader(
            accessor.Object,
            Mock.Of<ICommandRuleFactory>(MockBehavior.Strict),
            Mock.Of<ICommandValidator>(MockBehavior.Strict));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            loader.LoadAsync(
                Mock.Of<IMatch>(x => x.Id == matchId, MockBehavior.Strict),
                token));

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }
}
