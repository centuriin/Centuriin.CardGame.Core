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
/// <c>await using</c>. Call <see cref="CloseAsync(MatchSessionId, CancellationToken)"/>
/// for a session you opened. A caller that only finds a session uses it without
/// closing it. Concurrent closes can attempt to dispose the same session twice.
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
    /// A failed open releases the session created for the attempt.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// A session for the match was found, an authoritative match is recorded as aborted,
    /// or initialization encounters an invalid configuration or data source state.
    /// </exception>
    /// <exception cref="EngineException">
    /// Loading the match or synchronizing the session raised an engine exception.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// The session cache has been disposed.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation during opening.
    /// </exception>
    public Task<IMatchSession> OpenAsync(MatchId matchId, CancellationToken token);

    /// <summary>
    /// Closes the session with the specified identifier and releases its resources.
    /// </summary>
    /// <param name="sessionId">
    /// The identifier of the match session.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <remarks>
    /// Completes successfully when no active session has this identifier.
    /// </remarks>
    /// <exception cref="ObjectDisposedException">
    /// The session cache has been disposed.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task CloseAsync(MatchSessionId sessionId, CancellationToken token);

    /// <summary>
    /// Closes the active session associated with the match and releases its resources.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <remarks>
    /// Completes successfully when no active session is found for the match.
    /// </remarks>
    /// <exception cref="ObjectDisposedException">
    /// The session cache has been disposed.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task CloseAsync(MatchId matchId, CancellationToken token);

    /// <summary>
    /// Looks up an open session by its instance identifier.
    /// </summary>
    /// <param name="sessionId">
    /// The match session identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The active session, or <see langword="null"/> if no session is available.
    /// </returns>
    /// <exception cref="ObjectDisposedException">
    /// The session cache has been disposed.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public ValueTask<IMatchSession?> FindAsync(MatchSessionId sessionId, CancellationToken token);
}
