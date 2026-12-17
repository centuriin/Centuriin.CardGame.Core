using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

/// <summary>
/// Stores active match sessions by match identifier.
/// </summary>
/// <remarks>
/// The caller retains responsibility for disposing sessions stored in the cache.
/// </remarks>
public interface IMatchSessionsCache
{
    /// <summary>
    /// Finds a cached match session by its identifier.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The cached match session, or <see langword="null"/> if one is missing.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public ValueTask<IMatchSession?> FindAsync(MatchId matchId, CancellationToken token);

    /// <summary>
    /// Adds a session for a match identifier that has no cached session.
    /// </summary>
    /// <param name="session">
    /// The match session.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <remarks>
    /// A failed insertion leaves the session uncached and preserves any existing
    /// session for the same match identifier.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="session"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A session is already cached for the same match identifier.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public ValueTask AddAsync(IMatchSession session, CancellationToken token);

    /// <summary>
    /// Removes the cached session for the match.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The removed session, or <see langword="null"/> if none was cached.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public ValueTask<IMatchSession?> RemoveAsync(MatchId matchId, CancellationToken token);

    /// <summary>
    /// Removes all cached sessions.
    /// </summary>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The sessions removed from the cache.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public ValueTask<IEnumerable<IMatchSession>> ClearAsync(CancellationToken token);
}
