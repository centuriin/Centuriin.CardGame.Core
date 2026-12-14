using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Stores active match sessions by match identifier.
/// </summary>
public interface IMatchSessionsCache
{
    /// <summary>
    /// Finds a cached match session by its identifier.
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
    public ValueTask<IMatchSession?> FindAsync(MatchId matchId, CancellationToken token);

    /// <summary>
    /// Adds or replaces the cached session for a match identifier.
    /// </summary>
    /// <param name="session">
    /// The match session associated with the operation.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// A value task that completes when the operation finishes.
    /// </returns>
    public ValueTask AddAsync(IMatchSession session, CancellationToken token);

    /// <summary>
    /// Removes the cached session and waits for its disposal when present.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// A value task that completes when the operation finishes.
    /// </returns>
    public ValueTask RemoveByGameIdAsync(MatchId matchId, CancellationToken token);
}
