using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class GameSnapshotsRepository : IGameSnapshotsRepository
{
    private readonly ConcurrentDictionary<GameId, IGameSnapshot> _snapshots = [];

    /// <inheritdoc/>
    public Task AddOrUpdateSnapshotAsync(IGameSnapshot snapshot, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        token.ThrowIfCancellationRequested();

        _snapshots[snapshot.GameId] = GameSnapshot.Copy(snapshot);

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<IGameSnapshot?> FindAsync(GameId gameId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var result = _snapshots.TryGetValue(gameId, out var snapshot)
            ? GameSnapshot.Copy(snapshot)
            : null;

        return Task.FromResult<IGameSnapshot?>(result);
    }
}
