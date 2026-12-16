using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Engine.Models.Commands.Rules;

/// <summary>
/// Defines a command validation rule.
/// </summary>
/// <typeparam name="TCommand">
/// The concrete command type.
/// </typeparam>
public interface ICommandRule<in TCommand> : ICommandRule
    where TCommand : ICommand
{
    /// <inheritdoc cref="ICommandRule.Check"/>
    public CommandValidationResult Check(TCommand command, IReadOnlyMatchState gameState);

    /// <inheritdoc/>
    CommandValidationResult ICommandRule.Check(
        ICommand command,
        IReadOnlyMatchState gameState) =>
        Check((TCommand)command, gameState);
}
