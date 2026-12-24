using System.Collections.Concurrent;
using System.Collections.Immutable;

using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class MatchEventsRepository : IMatchEventsRepository
{
    private readonly ConcurrentDictionary<MatchId, ImmutableList<IMatchEventsBatch>> _history = [];

    /// <inheritdoc/>
    public Task AppendAsync(
        MatchId matchId,
        IMatchEventsBatch eventsBatch,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(eventsBatch);

        token.ThrowIfCancellationRequested();

        _history.AddOrUpdate(
            matchId,
            static (id, batch) => Append(id, [], batch),
            Append,
            eventsBatch);

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<BatchesCollection> ReadAfterAsync(
        MatchId matchId,
        MatchVersion version,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        if (!_history.TryGetValue(matchId, out var batches) || version.Value >= batches.Count)
        {
            return Task.FromResult(new BatchesCollection([]));
        }

        return Task.FromResult(
            new BatchesCollection(batches.GetRange(version.Value, batches.Count - version.Value)));
    }

    private static ImmutableList<IMatchEventsBatch> Append(
        MatchId matchId,
        ImmutableList<IMatchEventsBatch> batches,
        IMatchEventsBatch batch)
    {
        if (batch.MatchVersion.Value - batches.Count != 1)
        {
            throw new InvalidOperationException(
                $"Batch version {batch.MatchVersion.Value} must follow version {batches.Count}"
                + $" for match {matchId.Value}.");
        }

        return batches.Add(batch);
    }
}
