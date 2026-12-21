using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

/// <summary>
/// Stores match version and status metadata.
/// </summary>
public interface IMatchesRepository
{
    /// <summary>
    /// Finds the recorded status of a match.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The recorded status, or <see langword="null"/> if it is missing.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<MatchStatus?> FindStatusAsync(MatchId matchId, CancellationToken token);

    /// <summary>
    /// Updates the stored version of a match.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="newVersion">
    /// The match version to store.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task UpdateVersionAsync(
        MatchId matchId,
        MatchVersion newVersion,
        CancellationToken token);

    /// <summary>
    /// Updates the stored status of a match.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="newStatus">
    /// The match status to store.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task UpdateStatusAsync(
        MatchId matchId,
        MatchStatus newStatus,
        CancellationToken token);
}
