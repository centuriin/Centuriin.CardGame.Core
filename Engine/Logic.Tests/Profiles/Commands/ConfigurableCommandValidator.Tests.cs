using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Logic.Profiles.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Profiles.Commands;

public sealed class ConfigurableCommandValidatorTests
{
    [Fact(DisplayName = "Can be created without rule registrations.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var exception = Record.Exception(() => new ConfigurableCommandValidator());

        // Assert
        exception.Should().BeNull();
    }

    [Fact(DisplayName = "Freezes an empty registration set.")]
    [Trait("Category", "Unit")]
    public void CanFreezeWithoutCommands()
    {
        // Arrange
        var builder = new ConfigurableCommandValidator();

        // Act
        var built = builder.Freeze();

        // Assert
        built.Should().BeEmpty();
    }

    [Fact(DisplayName = "General rules precede specific rules in registration order.")]
    [Trait("Category", "Unit")]
    public void CanCombineSpecificAndGeneralRules()
    {
        // Arrange
        var builder = new ConfigurableCommandValidator();
        builder.AddGeneralRule<IGeneralRule>();
        builder.AddValidation<ICommand>()
            .AddRule<ISpecificRule>()
            .AddRule<ISecondSpecificRule>();
        builder.AddGeneralRule<ISecondGeneralRule>();

        var general = Mock.Of<IGeneralRule>(MockBehavior.Strict);

        var secondGeneral = Mock.Of<ISecondGeneralRule>(MockBehavior.Strict);

        var specific = Mock.Of<ISpecificRule>(MockBehavior.Strict);

        var secondSpecific = Mock.Of<ISecondSpecificRule>(MockBehavior.Strict);

        var factory = new Mock<ICommandRuleFactory>(MockBehavior.Strict);
        factory.Setup(x => x.Create<IGeneralRule>())
            .Returns(general);
        factory.Setup(x => x.Create<ISecondGeneralRule>())
            .Returns(secondGeneral);
        factory.Setup(x => x.Create<ISpecificRule>())
            .Returns(specific);
        factory.Setup(x => x.Create<ISecondSpecificRule>())
            .Returns(secondSpecific);

        // Act
        var factories = builder.Freeze()[typeof(ICommand)];
        ICommandRule[] rules =
        [
            factories[0](factory.Object),
            factories[1](factory.Object),
            factories[2](factory.Object),
            factories[3](factory.Object)
        ];

        // Assert
        factories.Should().HaveCount(4);
        rules.Should().Equal(general, secondGeneral, specific, secondSpecific);
    }

    [Fact(DisplayName = "Cannot register the same command validation twice.")]
    [Trait("Category", "Unit")]
    public void CanNotAddDuplicateCommand()
    {
        // Arrange
        var builder = new ConfigurableCommandValidator();
        builder.AddValidation<ICommand>();

        // Act
        var exception = Record.Exception(() =>
            builder.AddValidation<ICommand>());

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Cannot register the same general rule twice.")]
    [Trait("Category", "Unit")]
    public void CanNotAddDuplicateGeneralRule()
    {
        // Arrange
        var builder = new ConfigurableCommandValidator();
        builder.AddGeneralRule<IGeneralRule>();

        // Act
        var exception = Record.Exception(() =>
            builder.AddGeneralRule<IGeneralRule>());

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Cannot register the same rule twice for one command.")]
    [Trait("Category", "Unit")]
    public void CanNotAddDuplicateSpecificRule()
    {
        // Arrange
        var validation = new ConfigurableCommandValidator().AddValidation<ICommand>();
        validation.AddRule<ISpecificRule>();

        // Act
        var exception = Record.Exception(() =>
            validation.AddRule<ISpecificRule>());

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Cannot register command validations after freezing.")]
    [Trait("Category", "Unit")]
    public void CanNotAddCommandAfterFreeze()
    {
        // Arrange
        var builder = new ConfigurableCommandValidator();
        _ = builder.Freeze();

        // Act
        var exception = Record.Exception(() =>
            builder.AddValidation<ICommand>());

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Cannot register general rules after freezing.")]
    [Trait("Category", "Unit")]
    public void CanNotAddGeneralRuleAfterFreeze()
    {
        // Arrange
        var builder = new ConfigurableCommandValidator();
        _ = builder.Freeze();

        // Act
        var exception = Record.Exception(() =>
            builder.AddGeneralRule<IGeneralRule>());

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Cannot add rules through a retained command builder after freezing.")]
    [Trait("Category", "Unit")]
    public void CanNotAddSpecificRuleAfterFreeze()
    {
        // Arrange
        var builder = new ConfigurableCommandValidator();

        var validation = builder.AddValidation<ICommand>();
        _ = builder.Freeze();

        // Act
        var exception = Record.Exception(() =>
            validation.AddRule<ISpecificRule>());

        // Assert
        exception.Should().BeOfType<InvalidOperationException>();
    }

    public interface ISpecificRule : ICommandRule<ICommand>;

    public interface IGeneralRule : ICommandRule<ICommand>;

    public interface ISecondSpecificRule : ICommandRule<ICommand>;

    public interface ISecondGeneralRule : ICommandRule<ICommand>;
}
