using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application;

public sealed class MatchDescriptionsCreator : IMatchDescriptionsCreator
{
    private readonly IMatchDescriptionRepository _repository;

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
