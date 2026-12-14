using System.Collections.Immutable;

using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;

namespace Centuriin.CardGame.Core.Engine.Logic.Commands;

/// <summary>
/// Registers and evaluates validation rules for command types.
/// </summary>
public interface ICommandValidator
{
    /// <summary>
    /// Validates the command, stopping at the first failed rule.
    /// </summary>
    /// <param name="command">
    /// The command to process.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the command passes validation.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="command"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// No validation rules were registered for the command's concrete type.
    /// </exception>
    public bool IsValid(ICommand command);

    /// <summary>
    /// Registers the ordered validation rules for a command type.
    /// </summary>
    /// <param name="commandType">
    /// The concrete command type to register.
    /// </param>
    /// <param name="rules">
    /// The validation rules in evaluation order.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="commandType"/> or <paramref name="rules"/> is
    /// <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Validation rules were already registered for the command type.
    /// </exception>
    public void AddValidation(Type commandType, ImmutableList<ICommandRule> rules);
}
