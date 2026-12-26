using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Application.Models;

/// <summary>
/// Runs match lifecycle operations and commands.
/// </summary>
/// <remarks>
/// An engine failure, an error publishing a produced event batch, or cancellation
/// of that publication makes the session unavailable for subsequent operations.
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
    /// The engine encountered a game error during startup.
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
    /// The engine encountered a game error while processing the command.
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
    /// The restoration context contains invalid history.
    /// </exception>
    /// <exception cref="EngineException">
    /// The engine encountered a game error while replaying the recorded history.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// The session has failed or been disposed.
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
