using System.Collections.Immutable;

using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Engine.Logic.Commands;

/// <summary>
/// Checks commands against their registered validation rules.
/// </summary>
public sealed class CommandValidator : ICommandValidator
{
    private readonly ICoreLogger<CommandValidator> _logger;
    private readonly IReadOnlyMatchState _gameState;
    private readonly Dictionary<Type, ImmutableList<ICommandRule>> _validationMap = [];

    /// <summary>
    /// Creates a <see cref="CommandValidator"/>.
    /// </summary>
    /// <param name="logger">
    /// The diagnostic logger.
    /// </param>
    /// <param name="gameState">
    /// The match state.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="logger"/> or <paramref name="gameState"/> is
    /// <see langword="null"/>.
    /// </exception>
    public CommandValidator(
        ICoreLogger<CommandValidator> logger,
        IReadOnlyMatchState gameState)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;

        ArgumentNullException.ThrowIfNull(gameState);
        _gameState = gameState;
    }

    /// <inheritdoc/>
    public void AddValidation(
        Type commandType,
        ImmutableList<ICommandRule> rules)
    {
        ArgumentNullException.ThrowIfNull(commandType);
        ArgumentNullException.ThrowIfNull(rules);

        if (_validationMap.TryGetValue(commandType, out var _))
        {
            throw new EngineException(
                $"Validation for {commandType.Name} already added.");
        }

        _validationMap[commandType] = rules;
    }

    /// <inheritdoc/>
    public CommandValidationResult Validate(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_validationMap.TryGetValue(command.GetType(), out var rules))
        {
            throw new EngineException(
                $"Cannot validate command {command.GetType().Name}, " +
                "no rules are registered.");
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(
                "Start validation for command {Command}",
                command.GetType().Name);
        }

        foreach (var rule in rules)
        {
            CommandValidationResult result;

            try
            {
                result = rule.Check(command, _gameState);
            }
            catch (InvalidOperationException ex)
            {
                throw new EngineException(
                    $"Rule {rule.GetType().Name} failed for command" +
                    $" {command.GetType().Name}.",
                    ex);
            }

            if (!result.IsValid)
            {
                _logger.LogWarning(
                    "Rule {Rule} not passed for command {Command}",
                    rule.GetType().Name,
                    command.GetType().Name);

                return result;
            }

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(
                    "Rule {Rule} passed for command {Command}",
                    rule.GetType().Name,
                    command.GetType().Name);
            }
        }

        return CommandValidationResult.Passed;
    }
}
