using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

/// <summary>
/// Stores active sessions and supports lookup by match or session identifier.
/// </summary>
/// <remarks>
/// The caller is responsible for disposing removed sessions.
/// </remarks>
public interface IMatchSessionsCache
{
    /// <summary>
    /// Finds the cached session associated with a match.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token for implementations that support cancellation of the lookup.
    /// </param>
    /// <returns>
    /// The associated session, or <see langword="null"/> if none was found.
    /// </returns>
    public ValueTask<IMatchSession?> FindMatchRelatedAsync(MatchId matchId, CancellationToken token);

    /// <summary>
    /// Finds a cached match session by its identifier.
    /// </summary>
    /// <param name="sessionId">
    /// The match session identifier.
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
    public ValueTask<IMatchSession?> FindAsync(MatchSessionId sessionId, CancellationToken token);

    /// <summary>
    /// Stores a session and associates it with its match identifier.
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
    /// Removes a cached session by its instance identifier.
    /// </summary>
    /// <param name="sessionId">
    /// The match session identifier.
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
    public ValueTask<IMatchSession?> RemoveAsync(MatchSessionId sessionId, CancellationToken token);
}
