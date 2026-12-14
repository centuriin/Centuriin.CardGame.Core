using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;

namespace Centuriin.CardGame.Core.Engine.Models.Profiles.Commands;

/// <summary>
/// Builds command-specific and general validation rules.
/// </summary>
public interface IConfigurableCommandValidator
{
    /// <summary>
    /// Adds a rule to every registered command type.
    /// </summary>
    /// <typeparam name="TRule">
    /// The command validation rule type.
    /// </typeparam>
    /// <returns>
    /// This configuration builder.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The configuration is frozen or the general rule is already registered.
    /// </exception>
    public IConfigurableCommandValidator AddGeneralRule<TRule>()
        where TRule : ICommandRule<ICommand>;

    /// <summary>
    /// Registers the ordered validation rules for a command type.
    /// </summary>
    /// <typeparam name="TCommand">
    /// The concrete command type.
    /// </typeparam>
    /// <returns>
    /// The validation configuration for the command type.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The configuration is frozen or the command type is already registered.
    /// </exception>
    public IConfigurableCommandValidation<TCommand> AddValidation<TCommand>()
        where TCommand : ICommand;
}
