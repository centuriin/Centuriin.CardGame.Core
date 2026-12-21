using System.Collections.Immutable;

using Centuriin.CardGame.Core.Engine.Logic.Commands;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Logic.Tests.Commands;

public sealed class CommandValidatorTests
{
    [Fact(DisplayName = "Can be created.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var validator = new CommandValidator(
            Mock.Of<ICoreLogger<CommandValidator>>(MockBehavior.Strict),
            Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict));

        // Assert
        validator.Should().NotBeNull();
    }

    [Fact(DisplayName = "Cannot be created without a logger.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutLogger()
    {
        // Act
        var exception = Record.Exception(() =>
            new CommandValidator(
                null!,
                Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict)));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot be created without match state.")]
    [Trait("Category", "Unit")]
    public void CanNotBeCreatedWithoutGameState()
    {
        // Act
        var exception = Record.Exception(() =>
            new CommandValidator(
                Mock.Of<ICoreLogger<CommandValidator>>(MockBehavior.Strict),
                null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Checks registered rules in order with the supplied state.")]
    [Trait("Category", "Unit")]
    public void CanValidateRulesInOrder()
    {
        // Arrange
        var state = Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict);

        var command = Mock.Of<ICommand>(MockBehavior.Strict);

        var calls = new List<string>();
        var first = new Mock<ICommandRule>(MockBehavior.Strict);
        first.Setup(x => x.Check(command, state))
            .Callback(() => calls.Add("first"))
            .Returns(CommandValidationResult.Passed);

        var second = new Mock<ICommandRule>(MockBehavior.Strict);
        second.Setup(x => x.Check(command, state))
            .Callback(() => calls.Add("second"))
            .Returns(CommandValidationResult.Passed);

        var logger = new Mock<ICoreLogger<CommandValidator>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug))
            .Returns(false);

        var validator = new CommandValidator(
            logger.Object,
            state);
        validator.AddValidation(command.GetType(), [first.Object, second.Object]);

        // Act
        var result = validator.Validate(command);

        // Assert
        result.Should().Be(CommandValidationResult.Passed);
        calls.Should().Equal("first", "second");
    }

    [Fact(DisplayName = "Returns the first refusal without invoking later rules.")]
    [Trait("Category", "Unit")]
    public void CanStopAtFirstFailingRule()
    {
        // Arrange
        var state = Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict);

        var command = Mock.Of<ICommand>(MockBehavior.Strict);

        var calls = new List<string>();
        var first = new Mock<ICommandRule>(MockBehavior.Strict);
        first.Setup(x => x.Check(command, state))
            .Callback(() => calls.Add("first"))
            .Returns(CommandValidationResult.Passed);

        var second = new Mock<ICommandRule>(MockBehavior.Strict);
        second.Setup(x => x.Check(command, state))
            .Callback(() => calls.Add("second"))
            .Returns(CommandValidationResult.Rejected(1207));

        var warningCalls = 0;
        var logger = new Mock<ICoreLogger<CommandValidator>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug))
            .Returns(false);
        logger.Setup(x => x.LogWarning(It.IsAny<string>(), It.IsAny<object[]>()))
            .Callback(() => warningCalls++);

        var validator = new CommandValidator(
            logger.Object,
            state);
        validator.AddValidation(
            command.GetType(),
            [first.Object, second.Object, Mock.Of<ICommandRule>(MockBehavior.Strict)]);

        // Act
        var result = validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.StatusCode.Should().Be(1207);
        calls.Should().Equal("first", "second");
        warningCalls.Should().Be(1);
    }

    [Fact(DisplayName = "Can accept a registered command with no validation rules.")]
    [Trait("Category", "Unit")]
    public void CanValidateCommandWithoutRules()
    {
        // Arrange
        var command = Mock.Of<ICommand>(MockBehavior.Strict);

        var logger = new Mock<ICoreLogger<CommandValidator>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug))
            .Returns(false);

        var validator = new CommandValidator(
            logger.Object,
            Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict));
        validator.AddValidation(command.GetType(), []);

        // Act
        var result = validator.Validate(command);

        // Assert
        result.Should().Be(CommandValidationResult.Passed);
    }

    [Fact(DisplayName = "Cannot validate an unregistered command type.")]
    [Trait("Category", "Unit")]
    public void CanNotValidateUnregisteredCommand()
    {
        // Arrange
        var command = Mock.Of<ICommand>(MockBehavior.Strict);

        var validator = new CommandValidator(
            Mock.Of<ICoreLogger<CommandValidator>>(MockBehavior.Strict),
            Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            validator.Validate(command));

        // Assert
        exception.Should().BeOfType<EngineException>();
    }

    [Fact(DisplayName = "Cannot validate a null command.")]
    [Trait("Category", "Unit")]
    public void CanNotValidateNullCommand()
    {
        // Arrange
        var validator = new CommandValidator(
            Mock.Of<ICoreLogger<CommandValidator>>(MockBehavior.Strict),
            Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            validator.Validate(null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot register validation without a command type.")]
    [Trait("Category", "Unit")]
    public void CanNotRegisterWithoutCommandType()
    {
        // Arrange
        var validator = new CommandValidator(
            Mock.Of<ICoreLogger<CommandValidator>>(MockBehavior.Strict),
            Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            validator.AddValidation(null!, []));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Cannot register validation without a rule collection.")]
    [Trait("Category", "Unit")]
    public void CanNotRegisterWithoutRules()
    {
        // Arrange
        var validator = new CommandValidator(
            Mock.Of<ICoreLogger<CommandValidator>>(MockBehavior.Strict),
            Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict));

        // Act
        var exception = Record.Exception(() =>
            validator.AddValidation(typeof(ICommand), null!));

        // Assert
        exception.Should().BeOfType<ArgumentNullException>();
    }

    [Fact(DisplayName = "Rejects duplicate registration and retains the original rules.")]
    [Trait("Category", "Unit")]
    public void CanNotRegisterDuplicateValidation()
    {
        // Arrange
        var command = Mock.Of<ICommand>(MockBehavior.Strict);

        var logger = new Mock<ICoreLogger<CommandValidator>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug))
            .Returns(false);

        var validator = new CommandValidator(
            logger.Object,
            Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict));
        validator.AddValidation(command.GetType(), ImmutableList<ICommandRule>.Empty);

        // Act
        var exception = Record.Exception(() =>
            validator.AddValidation(
                command.GetType(),
                [Mock.Of<ICommandRule>(MockBehavior.Strict)]));

        var result = validator.Validate(command);

        // Assert
        exception.Should().BeOfType<EngineException>();
        result.Should().Be(CommandValidationResult.Passed);
    }

    [Fact(DisplayName = "Wraps a rule failure without evaluating later rules.")]
    [Trait("Category", "Unit")]
    public void CanPropagateRuleFailure()
    {
        // Arrange
        var state = Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict);

        var command = Mock.Of<ICommand>(MockBehavior.Strict);

        var first = new Mock<ICommandRule>(MockBehavior.Strict);
        first.Setup(x => x.Check(command, state))
            .Throws<InvalidOperationException>();

        var logger = new Mock<ICoreLogger<CommandValidator>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug))
            .Returns(false);

        var validator = new CommandValidator(
            logger.Object,
            state);
        validator.AddValidation(
            command.GetType(),
            [first.Object, Mock.Of<ICommandRule>(MockBehavior.Strict)]);

        // Act
        var exception = Record.Exception(() =>
            validator.Validate(command));
        var cause = exception?.InnerException;

        // Assert
        exception.Should().BeOfType<EngineException>();
        cause.Should().BeOfType<InvalidOperationException>();
    }

    [Fact(DisplayName = "Passes through an already classified rule failure.")]
    [Trait("Category", "Unit")]
    public void PropagatesEngineExceptionWithoutWrapping()
    {
        // Arrange
        var state = Mock.Of<IReadOnlyMatchState>(MockBehavior.Strict);
        var command = Mock.Of<ICommand>(MockBehavior.Strict);

        var rule = new Mock<ICommandRule>(MockBehavior.Strict);
        rule.Setup(x => x.Check(command, state))
            .Throws<EngineException>();

        var logger = new Mock<ICoreLogger<CommandValidator>>(MockBehavior.Strict);
        logger.Setup(x => x.IsEnabled(LogLevel.Debug))
            .Returns(false);

        var validator = new CommandValidator(logger.Object, state);
        validator.AddValidation(command.GetType(), [rule.Object]);

        // Act
        var exception = Record.Exception(() => validator.Validate(command));
        var cause = exception?.InnerException;

        // Assert
        exception.Should().BeOfType<EngineException>();
        cause.Should().BeNull();
    }
}
