using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class GameEventsRepository : IGameEventsRepository
{
    private readonly ConcurrentDictionary<GameId, Queue<IGameEventsBatch>> _batches = [];

    /// <inheritdoc/>
    public Task AddAsync(
        GameId gameId,
        IGameEventsBatch eventsBatch,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(eventsBatch);

        token.ThrowIfCancellationRequested();

        if (_batches.TryGetValue(gameId, out var queue))
        {
            queue.Enqueue(eventsBatch);
        }
        else
        {
            queue = new Queue<IGameEventsBatch>();
        }

        queue.Enqueue(eventsBatch);

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<IGameEventsBatch>> ReadAfterAsync(
        GameId gameId,
        GameVersion version,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        if (!_batches.TryGetValue(gameId, out var queue))
        {
            return Task.FromResult<IReadOnlyList<IGameEventsBatch>>([]);
        }

        var history = queue
            .Where(record => record.GameVersion > version)
            .OrderBy(record => record.GameVersion)
            .ToList();

        return Task.FromResult<IReadOnlyList<IGameEventsBatch>>(history);
    }
}
