using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Creates match descriptions and saves them in the configured repository.
/// </summary>
public sealed class MatchDescriptionsCreator : IMatchDescriptionsCreator
{
    private readonly IMatchDescriptionRepository _repository;
    private readonly IModulable<IMatchDescriptionFactory> _modulable;

    /// <summary>
    /// Creates a <see cref="MatchDescriptionsCreator"/>.
    /// </summary>
    /// <param name="repository">
    /// The match description repository.
    /// </param>
    /// <param name="modulable">
    /// Resolves the match description factory for the selected game.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="repository"/> or <paramref name="modulable"/> is
    /// <see langword="null"/>.
    /// </exception>
    public MatchDescriptionsCreator(
        IMatchDescriptionRepository repository,
        IModulable<IMatchDescriptionFactory> modulable)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;

        ArgumentNullException.ThrowIfNull(modulable);
        _modulable = modulable;
    }

    /// <inheritdoc/>
    public async Task<MatchDescription> CreateAsync(
        GameTypeId gameTypeId,
        IGameSettings settings,
        IEnumerable<PlayerId> players,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(players);

        token.ThrowIfCancellationRequested();

        var participants = Array.AsReadOnly(players.ToArray());

        var factory = await _modulable.ResolveSingleAsync(gameTypeId, token);

        var description = factory.Create(
            new(Guid.CreateVersion7()),
            gameTypeId,
            settings,
            participants);

        await _repository.AddAsync(description, token);

        return description;
    }
}
