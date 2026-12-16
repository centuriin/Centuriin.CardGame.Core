using Centuriin.CardGame.Core.Engine.Logic.Commands;
using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Engine.Logic.Profiles.Commands;

using IMatchGameProfileAccessor = IMatchContextAccessor<MatchGameProfileContextRequest, MatchGameProfileContext>;

/// <summary>
/// Loads a match profile's command validation rules into the validator.
/// </summary>
public sealed class GameCommandValidatorLoader : IMatchLoader
{
    private readonly IMatchGameProfileAccessor _profileContextAccessor;
    private readonly ICommandRuleFactory _factory;
    private readonly ICommandValidator _validator;

    private readonly ConfigurableCommandValidator _configurableValidator = new();

    /// <summary>
    /// Creates a <see cref="GameCommandValidatorLoader"/>.
    /// </summary>
    /// <param name="profileContextAccessor">
    /// The match profile accessor.
    /// </param>
    /// <param name="factory">
    /// The factory used to create the configured command rules.
    /// </param>
    /// <param name="validator">
    /// The command validator to configure.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="profileContextAccessor"/>, <paramref name="factory"/>, or
    /// <paramref name="validator"/> is <see langword="null"/>.
    /// </exception>
    public GameCommandValidatorLoader(
        IMatchGameProfileAccessor profileContextAccessor,
        ICommandRuleFactory factory,
        ICommandValidator validator)
    {
        ArgumentNullException.ThrowIfNull(profileContextAccessor);
        _profileContextAccessor = profileContextAccessor;

        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;

        ArgumentNullException.ThrowIfNull(validator);
        _validator = validator;
    }

    /// <inheritdoc/>
    public async Task LoadAsync(IMatch match, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var profile = 
            (await _profileContextAccessor.GetContextAsync(
                new(match.Id), 
                token))
            .Profile;

        profile.Configure(_configurableValidator);

        var validationMap = _configurableValidator.Freeze();

        foreach (var (commandType, fabric) in validationMap)
        {
            _validator.AddValidation(
                commandType,
                [.. fabric.Select(x => x.Invoke(_factory))]);
        }
    }
}
