using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class MatchSnapshotsRepository : IMatchSnapshotsRepository
{
    private readonly ConcurrentDictionary<MatchId, IMatchSnapshot> _snapshots = [];

    /// <inheritdoc/>
    public Task AddOrUpdateSnapshotAsync(IMatchSnapshot snapshot, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        token.ThrowIfCancellationRequested();

        _snapshots[snapshot.MatchId] = MatchSnapshot.Copy(snapshot);

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<IMatchSnapshot?> FindAsync(MatchId matchId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var result = _snapshots.TryGetValue(matchId, out var snapshot)
            ? MatchSnapshot.Copy(snapshot)
            : null;

        return Task.FromResult<IMatchSnapshot?>(result);
    }
}
