using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Commands.Rules;

/// <summary>
/// Checks whether a command is allowed in the current match state.
/// </summary>
/// <typeparam name="TCommand">
/// The concrete command type.
/// </typeparam>
public interface ICommandRule<in TCommand> : ICommandRule
    where TCommand : ICommand
{
    /// <inheritdoc cref="ICommandRule.Check"/>
    public bool Check(TCommand command, IReadOnlyMatchState gameState);

    /// <inheritdoc/>
    bool ICommandRule.Check(ICommand command, IReadOnlyMatchState gameState) =>
        Check((TCommand)command, gameState);
}
