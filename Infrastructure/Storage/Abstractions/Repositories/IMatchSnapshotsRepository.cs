using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

/// <summary>
/// Stores and retrieves match snapshots.
/// </summary>
public interface IMatchSnapshotsRepository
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
    public Task AddOrUpdateSnapshotAsync(IMatchSnapshot snapshot, CancellationToken token);

    /// <summary>
    /// Finds a stored snapshot by match identifier.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// The matching value, or <see langword="null"/> when it is not found.
    /// </returns>
    public Task<IMatchSnapshot?> FindAsync(MatchId matchId, CancellationToken token);
}
