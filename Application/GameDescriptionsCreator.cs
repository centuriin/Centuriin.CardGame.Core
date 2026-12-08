using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application;

public sealed class GameDescriptionsCreator : IGameDescriptionsCreator
{
    private readonly IGameDescriptionRepository _repository;

    public GameDescriptionsCreator(IGameDescriptionRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    /// <inheritdoc/>
    public async Task<GameDescription> CreateAsync(
        GameTypeId gameTypeId,
        IGameSettings settings,
        IEnumerable<PlayerId> players,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(players);

        token.ThrowIfCancellationRequested();

        var description = new GameDescription(
            new(Guid.CreateVersion7()),
            gameTypeId,
            settings,
            [.. players]);

        await _repository.AddAsync(description, token);

        return description;
    }
}
