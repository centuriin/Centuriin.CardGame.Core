namespace Centuriin.CardGame.Core.Engine.Commands.Rules;

using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.Root.State;

/// <summary>
/// Defines a command validation rule.
/// </summary>
public interface ICommandRule
{
    /// <summary>
    /// Checks whether the match state allows the command.
    /// </summary>
    /// <param name="command">
    /// The command to process.
    /// </param>
    /// <param name="gameState">
    /// The match state.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the command passes validation; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    public bool Check(ICommand command, IReadOnlyMatchState gameState);
}
