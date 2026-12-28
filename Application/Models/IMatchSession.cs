using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Application.Models;

/// <summary>
/// Runs match lifecycle operations and commands.
/// </summary>
/// <remarks>
/// An <see cref="EngineException"/> during an operation makes the session
/// unavailable for subsequent operations, including when the exception comes
/// from a notification handler. The local failure notification uses the
/// operation's cancellation token. An exception while reporting the failure
/// can replace the original exception returned to the caller.
/// </remarks>
public interface IMatchSession
{
    /// <summary>
    /// Gets the unique identifier of this session instance.
    /// </summary>
    public MatchSessionId Id { get; }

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

    public bool IsFailed { get; }

    /// <summary>
    /// Starts a created match and publishes a startup notification.
    /// </summary>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <remarks>
    /// Starting leaves matches in all other states unchanged.
    /// </remarks>
    /// <exception cref="ObjectDisposedException">
    /// The session has failed or been disposed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The startup result is unsupported.
    /// </exception>
    /// <exception cref="EngineException">
    /// Startup or publication of its notification raised an engine exception.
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
    /// The session has failed or been disposed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The command result is unsupported.
    /// </exception>
    /// <exception cref="EngineException">
    /// Command processing or publication of its outcome raised an engine exception.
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
    /// <remarks>
    /// An empty response leaves the match unchanged. A successful replay of a
    /// nonempty response publishes one restoration notification.
    /// Replay and publication failures propagate without retry or guaranteed rollback.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// The restoration context contains invalid history.
    /// </exception>
    /// <exception cref="EngineException">
    /// Reading or replaying the history or publishing the restoration notification
    /// raised an engine exception.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// The session has failed or been disposed.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task SynchronizeAsync(CancellationToken token);
}
