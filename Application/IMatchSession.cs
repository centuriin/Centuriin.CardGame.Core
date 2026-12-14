using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Runs match lifecycle operations and commands.
/// </summary>
/// <remarks>
/// Serialize operations and state or version reads for each session. Dispose it when
/// finished or remove it through <see cref="IMatchSessionsCache.RemoveByGameIdAsync"/>.
/// </remarks>
public interface IMatchSession : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Gets the match identifier.
    /// </summary>
    public MatchId MatchId { get; }

    /// <summary>
    /// Gets the match type identifier.
    /// </summary>
    public GameTypeId GameTypeId { get; }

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
    /// The match is outside the created state or returns an unsupported startup result.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task StartAsync(CancellationToken token);

    /// <summary>
    /// Processes a command and publishes its outcome.
    /// </summary>
    /// <param name="command">
    /// The command to process.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="command"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// The session has been disposed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The command targets another match, the match is outside the running state,
    /// validation rules are missing, or the match returns an unsupported result.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task ExecuteAsync(ICommand command, CancellationToken token);

    /// <summary>
    /// Replays batches after the current version.
    /// </summary>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// An event belongs to another match, a batch skips or repeats a version, or replay
    /// from version zero begins with an event other than a match start.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// The session has been disposed.
    /// </exception>
    /// <remarks>
    /// Publishes one restoration notification after replaying batches. An empty replay
    /// leaves the session untouched.
    /// </remarks>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task RestoreAsync(CancellationToken token);
}
