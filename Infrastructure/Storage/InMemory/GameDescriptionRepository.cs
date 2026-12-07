using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class GameDescriptionRepository : IGameDescriptionRepository
{
    private readonly ConcurrentDictionary<GameId, GameDescription> _descriptions = [];

    /// <inheritdoc/>
    public Task<GameDescription?> FindAsync(GameId gameId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        return Task.FromResult(_descriptions.GetValueOrDefault(gameId));
    }

    /// <inheritdoc/>
    public Task AddAsync(GameDescription gameDescription, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(gameDescription);

        token.ThrowIfCancellationRequested();

        _descriptions[gameDescription.GameId] = gameDescription;

        return Task.CompletedTask;
    }
}
