using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Engine;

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
    /// <exception cref="ArgumentNullException">
    /// <paramref name="snapshot"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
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
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<IMatchSnapshot?> FindAsync(MatchId matchId, CancellationToken token);
}
