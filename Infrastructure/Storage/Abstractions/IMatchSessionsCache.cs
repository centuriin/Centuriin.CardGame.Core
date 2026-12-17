using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

/// <summary>
/// Stores active match sessions by match identifier.
/// </summary>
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
    /// Adds or replaces the cached session for a match identifier.
    /// </summary>
    /// <param name="session">
    /// The match session.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="session"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public ValueTask AddAsync(IMatchSession session, CancellationToken token);

    /// <summary>
    /// Removes and disposes any cached session for the match.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public ValueTask<IMatchSession?> RemoveAsync(MatchId matchId, CancellationToken token);

    public ValueTask<IEnumerable<IMatchSession>> ClearAsync(CancellationToken token);
}
