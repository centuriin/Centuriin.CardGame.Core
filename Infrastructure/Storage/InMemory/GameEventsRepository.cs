using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class GameEventsRepository : IGameEventsRepository
{
    private readonly ConcurrentQueue<StoredBatch> _batches = [];

    /// <inheritdoc/>
    public Task AddAsync(IGameEventsBatch eventsBatch, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(eventsBatch);

        token.ThrowIfCancellationRequested();

        var batch = new StoredBatch(eventsBatch.GameVersion, [.. eventsBatch.Events]);

        token.ThrowIfCancellationRequested();
        _batches.Enqueue(batch);

        return Task.CompletedTask;
    }

    private sealed record StoredBatch(GameVersion Version, IGameEvent[] Events);
}
