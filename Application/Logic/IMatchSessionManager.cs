using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Owns the active match sessions in the host or client that uses it.
/// </summary>
/// <remarks>
/// Serialize open operations for the same match and finish using a session before
/// closing it. References returned by this manager are borrowed. Leave disposal
/// to the manager, including disposal through <see langword="using"/> or
/// <c>await using</c>. Call <see cref="CloseAsync"/> for a session you opened.
/// A caller that only finds a session uses it without closing it.
/// </remarks>
public interface IMatchSessionManager
{
    /// <summary>
    /// Opens and initializes a session before making it available for lookup.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The active session owned by this manager.
    /// </returns>
    /// <remarks>
    /// Opening applies the snapshot and recorded history before publishing the session.
    /// A failed open releases the session created for the attempt.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// A session is already open, an authoritative match is recorded as aborted,
    /// or initialization encounters an invalid configuration or data source state.
    /// </exception>
    /// <exception cref="EngineException">
    /// A game error occurred while loading the match or replaying its history.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// The manager has been disposed.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation during opening.
    /// </exception>
    public Task<IMatchSession> OpenAsync(MatchId matchId, CancellationToken token);

    /// <summary>
    /// Removes the active session from lookup and releases its resources.
    /// </summary>
    /// <param name="sessionId">
    /// The identifier of the match session.
    /// </param>
    /// <param name="token">
    /// The cancellation token used until the session is removed.
    /// </param>
    /// <remarks>
    /// Cleanup continues after removal even if cancellation is requested. A
    /// cleanup failure propagates and the session remains unavailable for lookup.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// No active session is available for the match.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// The manager has been disposed.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation before removal.
    /// </exception>
    public Task CloseAsync(MatchSessionId sessionId, CancellationToken token);

    public Task CloseAsync(MatchId matchId, CancellationToken token);

    /// <summary>
    /// Looks up an already open session without changing its lifecycle.
    /// </summary>
    /// <param name="sessionId">
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The active session, or <see langword="null"/> if no session is available.
    /// </returns>
    /// <exception cref="ObjectDisposedException">
    /// The manager has been disposed.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public ValueTask<IMatchSession?> FindAsync(MatchSessionId sessionId, CancellationToken token);
}
