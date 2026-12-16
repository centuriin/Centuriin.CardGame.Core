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
    /// Gets the registered match type identifier.
    /// </summary>
    public GameTypeId TypeId { get; }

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
    /// <exception cref="InvalidOperationException">
    /// The match is populated or not in the created state, the snapshot belongs to
    /// another match or type, or the turn order is incomplete.
    /// </exception>
    public void LoadSnapshot(IMatchSnapshot snapshot);

    /// <summary>
    /// Replays a batch without producing new events.
    /// </summary>
    /// <param name="batch">
    /// The event batch for the next version.
    /// </param>
    /// <remarks>
    /// A newly created match requires a start event first.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="batch"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The match, version, or match state is invalid for this batch.
    /// </exception>
    public void Apply(IMatchEventsBatch batch);

    /// <summary>
    /// Starts a created match.
    /// </summary>
    /// <returns>
    /// The startup outcome and match version.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The match is not in the created state.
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
    /// <exception cref="InvalidOperationException">
    /// The command targets another match, the match status is invalid, the command
    /// type is unregistered, or a rule found an invalid match state.
    /// </exception>
    public IEngineResult Execute(ICommand command);
}
