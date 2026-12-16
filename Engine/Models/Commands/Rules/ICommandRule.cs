using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Engine.Models.Commands.Rules;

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
    /// A successful validation result or the reason for rejection.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="command"/> or <paramref name="gameState"/> is
    /// <see langword="null"/>.
    /// </exception>
    public CommandValidationResult Check(ICommand command, IReadOnlyMatchState gameState);
}
