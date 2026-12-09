using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

/// <summary>
/// Stores and retrieves game snapshots.
/// </summary>
public interface IGameSnapshotsRepository
{
    /// <summary>
    /// Stores or replaces the supplied snapshot.
    /// </summary>
    /// <param name="snapshot">
    /// The snapshot to store.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// A task that completes when the operation finishes.
    /// </returns>
    public Task AddOrUpdateSnapshotAsync(IGameSnapshot snapshot, CancellationToken token);

    /// <summary>
    /// Finds a stored snapshot by game identifier.
    /// </summary>
    /// <param name="gameId">
    /// The identifier of the game.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// The matching value, or <see langword="null"/> when it is not found.
    /// </returns>
    public Task<IGameSnapshot?> FindAsync(GameId gameId, CancellationToken token);
}
