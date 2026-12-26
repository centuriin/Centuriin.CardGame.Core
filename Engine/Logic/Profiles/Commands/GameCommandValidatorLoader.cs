using Centuriin.CardGame.Core.Engine.Logic.Commands;
using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Engine.Logic.Profiles.Commands;

/// <summary>
/// Loads a match profile's command validation rules into the validator.
/// </summary>
public sealed class GameCommandValidatorLoader : IMatchLoader
{
    private readonly ICommandRuleFactory _factory;
    private readonly ICommandValidator _validator;

    private readonly ConfigurableCommandValidator _configurableValidator = new();

    /// <summary>
    /// Creates a <see cref="GameCommandValidatorLoader"/>.
    /// </summary>
    /// <param name="factory">
    /// The factory used to create the configured command rules.
    /// </param>
    /// <param name="validator">
    /// The command validator to configure.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="factory"/> or <paramref name="validator"/> is <see langword="null"/>.
    /// </exception>
    public GameCommandValidatorLoader(
        ICommandRuleFactory factory,
        ICommandValidator validator)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;

        ArgumentNullException.ThrowIfNull(validator);
        _validator = validator;
    }

    /// <inheritdoc/>
    public void Load(IMatch match, MatchLoadingContext context)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(context);

        context.Profile.Configure(_configurableValidator);

        var validationMap = _configurableValidator.Freeze();

        foreach (var (commandType, fabric) in validationMap)
        {
            _validator.AddValidation(
                commandType,
                [.. fabric.Select(x => x.Invoke(_factory))]);
        }
    }
}
