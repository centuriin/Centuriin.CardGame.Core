using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Application.Models;

/// <summary>
/// Runs match lifecycle operations and commands.
/// </summary>
/// <remarks>
/// Serialize all session access and finish using the session before it is closed.
/// A session obtained from a session manager is borrowed. Leave calls to
/// <see cref="IDisposable.Dispose"/> and <see cref="IAsyncDisposable.DisposeAsync"/>
/// to the manager and avoid <see langword="using"/> and <c>await using</c> for
/// borrowed references.
/// </remarks>
public interface IMatchSession : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Gets the match identifier.
    /// </summary>
    public MatchId MatchId { get; }

    /// <summary>
    /// Gets the live read-only match state.
    /// </summary>
    public IReadOnlyMatchState State { get; }

    /// <summary>
    /// Gets the current event-batch version.
    /// </summary>
    public MatchVersion Version { get; }

    /// <summary>
    /// Starts the match and publishes a startup notification.
    /// </summary>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="ObjectDisposedException">
    /// The session has been disposed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The match is not in the created state or the startup result is unsupported.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task StartAsync(CancellationToken token);

    /// <summary>
    /// Processes a command and publishes its outcome.
    /// </summary>
    /// <param name="command">
    /// The command for this match.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The outcome and version after publication, with the rejection reason code or
    /// <see cref="CommandReason.NONE"/> on success.
    /// </returns>
    /// <remarks>
    /// Publication failure or cancellation propagates without retry or guaranteed
    /// rollback. A failed operation may have already applied the command.
    /// Successful publication does not guarantee persistence of the match history.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="command"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// The session has been disposed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The command targets another match, the match status is invalid, the command
    /// type is unregistered, a rule found an invalid match state, or the result is
    /// unsupported.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<CommandResult> ExecuteAsync(ICommand command, CancellationToken token);

    /// <summary>
    /// Reads and replays recorded batches strictly after the current version.
    /// </summary>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// The context or an event targets another match, a version is out of order,
    /// skipped, or repeated, replay from version zero lacks a start event,
    /// or the match status does not allow replay.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// The session has been disposed.
    /// </exception>
    /// <remarks>
    /// An empty response leaves the match unchanged. A successful replay of a
    /// nonempty response publishes one restoration notification.
    /// Replay and publication failures propagate without retry or guaranteed rollback.
    /// </remarks>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task SynchronizeAsync(CancellationToken token);
}
