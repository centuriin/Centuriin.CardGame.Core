using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class MatchEventsRepository : IMatchEventsRepository
{
    private readonly ConcurrentDictionary<MatchId, ConcurrentQueue<IMatchEventsBatch>> _batches = [];

    /// <inheritdoc/>
    public Task AddAsync(
        MatchId matchId,
        IMatchEventsBatch eventsBatch,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(eventsBatch);

        token.ThrowIfCancellationRequested();

        var queue = _batches.GetOrAdd(matchId, static _ => new ConcurrentQueue<IMatchEventsBatch>());
        queue.Enqueue(eventsBatch);

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<IMatchEventsBatch>> ReadAfterAsync(
        MatchId matchId,
        MatchVersion version,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        if (!_batches.TryGetValue(matchId, out var queue))
        {
            return Task.FromResult<IReadOnlyList<IMatchEventsBatch>>([]);
        }

        var history = queue
            .Where(record => record.MatchVersion > version)
            .OrderBy(record => record.MatchVersion)
            .ToList();

        return Task.FromResult<IReadOnlyList<IMatchEventsBatch>>(history);
    }
}
