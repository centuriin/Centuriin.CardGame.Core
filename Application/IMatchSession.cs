using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Coordinates the lifecycle and command execution of a match session.
/// </summary>
/// <remarks>
/// Callers must serialize session operations and reads of its live state and version.
/// Dispose the session when it is no longer needed.
/// Removing a session through <see cref="IMatchSessionsCache.RemoveByGameIdAsync"/> also disposes it.
/// </remarks>
public interface IMatchSession : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Gets the identifier of the associated match.
    /// </summary>
    public MatchId MatchId { get; }

    /// <summary>
    /// Gets the identifier of the match type.
    /// </summary>
    public GameTypeId GameTypeId { get; }

    /// <summary>
    /// Gets the live read-only view of the match state.
    /// </summary>
    public IReadOnlyMatchState State { get; }

    /// <summary>
    /// Gets the current event-batch version of the match.
    /// </summary>
    public MatchVersion Version { get; }

    /// <summary>
    /// Starts the match and publishes the corresponding application notification.
    /// </summary>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// A task that completes when the operation finishes.
    /// </returns>
    public Task StartAsync(CancellationToken token);

    /// <summary>
    /// Validates a command, executes it when authoritative, and publishes the resulting notification.
    /// </summary>
    /// <param name="command">
    /// The command to validate or execute.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// A task that completes when the operation finishes.
    /// </returns>
    public Task ExecuteAsync(ICommand command, CancellationToken token);

    /// <summary>
    /// Loads and applies recorded event batches after the current version and publishes the restored match version.
    /// </summary>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// A task that completes when the operation finishes.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The recorded history is invalid, such as when it belongs to another match, skips or repeats a version,
    /// or does not begin with a start event when restoring from session version 0.
    /// </exception>
    /// <remarks>
    /// If no recorded batches follow the current version, this operation does nothing.
    /// After all batches are applied successfully, one restored event is published with the resulting match version.
    /// </remarks>
    public Task RestoreAsync(CancellationToken token);
}
