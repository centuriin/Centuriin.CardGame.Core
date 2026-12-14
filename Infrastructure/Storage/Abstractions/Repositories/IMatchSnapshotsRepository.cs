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
    /// The cancellation token.
    /// </param>
    public Task AddOrUpdateSnapshotAsync(IMatchSnapshot snapshot, CancellationToken token);

    /// <summary>
    /// Finds a stored snapshot by match identifier.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The stored snapshot, or <see langword="null"/> if one is missing.
    /// </returns>
    public Task<IMatchSnapshot?> FindAsync(MatchId matchId, CancellationToken token);
}
