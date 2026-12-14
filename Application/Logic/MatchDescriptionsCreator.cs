using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Creates match descriptions and saves them in the configured repository.
/// </summary>
public sealed class MatchDescriptionsCreator : IMatchDescriptionsCreator
{
    private readonly IMatchDescriptionRepository _repository;

    /// <summary>
    /// Creates a <see cref="MatchDescriptionsCreator"/>.
    /// </summary>
    /// <param name="repository">
    /// The match description repository.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="repository"/> is <see langword="null"/>.
    /// </exception>
    public MatchDescriptionsCreator(IMatchDescriptionRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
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

        var description = new MatchDescription(
            new(Guid.CreateVersion7()),
            gameTypeId,
            settings,
            [.. players]);

        await _repository.AddAsync(description, token);

        return description;
    }
}
