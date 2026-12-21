using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Engine.Results;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Models.Engine;

/// <summary>
/// Exposes match state and operations.
/// </summary>
/// <remarks>
/// Serialize operations per match instance.
/// </remarks>
public interface IMatch
{
    /// <summary>
    /// Gets the match identifier.
    /// </summary>
    public MatchId Id { get; }

    /// <summary>
    /// Gets the latest processed batch version.
    /// </summary>
    public MatchVersion Version { get; }

    /// <summary>
    /// Gets the read-only match state.
    /// </summary>
    public IReadOnlyMatchState State { get; }

    /// <summary>
    /// Captures the current match state.
    /// </summary>
    /// <returns>
    /// A snapshot with independent entity copies.
    /// </returns>
    public IMatchSnapshot GetSnapshot();

    /// <summary>
    /// Restores a created match from its snapshot.
    /// </summary>
    /// <param name="snapshot">
    /// The snapshot with an initialized turn cycle and queue.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="snapshot"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="EngineException">
    /// The match is populated or not in the created state, the snapshot belongs to
    /// another match, the turn order is incomplete, or snapshot application failed.
    /// </exception>
    public void LoadSnapshot(IMatchSnapshot snapshot);

    /// <summary>
    /// Replays recorded batches without producing new events.
    /// </summary>
    /// <param name="batches">
    /// The consecutive batches beginning at the next version, or an empty collection.
    /// </param>
    /// <remarks>
    /// From version zero, the first event must be a <see cref="MatchStartedEvent"/>.
    /// The match validates the history before replay and advances its version after
    /// each applied batch. An empty collection leaves the match unchanged.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="batches"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="EngineException">
    /// An event targets another match, the first batch version skips or repeats
    /// history, replay from version zero lacks a start event, or the match status
    /// does not allow replay or an event could not be applied.
    /// </exception>
    public void Apply(BatchesCollection batches);

    /// <summary>
    /// Starts a created match.
    /// </summary>
    /// <returns>
    /// The startup outcome and match version.
    /// </returns>
    /// <exception cref="EngineException">
    /// The match is not in the created state or startup processing failed.
    /// </exception>
    public IEngineResult Start();

    /// <summary>
    /// Validates and executes or prepares a command.
    /// </summary>
    /// <param name="command">
    /// The command to process.
    /// </param>
    /// <returns>
    /// The outcome and match version, including a reason code on rejection.
    /// </returns>
    /// <remarks>
    /// Created, finished, and aborted matches reject commands before rule evaluation.
    /// A rejection leaves the match at the same version.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="command"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="EngineException">
    /// The command targets another match, the match status is invalid, the command
    /// type is unregistered, or command processing failed.
    /// </exception>
    public IEngineResult Execute(ICommand command);

    /// <summary>
    /// Marks the match as aborted.
    /// </summary>
    public void Abort();
}
