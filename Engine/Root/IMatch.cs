using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Root;

/// <summary>
/// Exposes match state and the operations supported by authoritative games and replicas.
/// </summary>
/// <remarks>
/// Callers must serialize operations on the same match instance.
/// </remarks>
public interface IMatch
{
    /// <summary>
    /// Gets the identifier of the match.
    /// </summary>
    public MatchId Id { get; }

    /// <summary>
    /// Gets the identifier of the registered match type.
    /// </summary>
    public GameTypeId TypeId { get; }

    /// <summary>
    /// Gets the version of the latest event batch processed by this match.
    /// </summary>
    public MatchVersion Version { get; }

    /// <summary>
    /// Gets the current match state without exposing editing operations.
    /// </summary>
    public IReadOnlyMatchState State { get; }

    /// <summary>
    /// Captures the current version, turn order, allocator position, and independent copies of the match entities.
    /// </summary>
    public IMatchSnapshot GetSnapshot();

    /// <summary>
    /// Loads state from match snapshot.
    /// </summary>
    /// <param name="snapshot">
    /// Snapshot.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// When <paramref name="snapshot"/> is <see langword="null"/>.
    /// </exception>
    public void LoadSnapshot(IMatchSnapshot snapshot);

    /// <summary>
    /// Applies the next recorded event batch without producing successor events.
    /// </summary>
    /// <param name="batch">
    /// The ordered batch of domain events.
    /// </param>
    /// <remarks>
    /// The batch version must equal the current version plus one. A created match can apply its
    /// first batch when it begins with a <see cref="MatchStartedEvent"/> for that match.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// The batch is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The batch version is not the next version or the match is outside a state that accepts the batch.
    /// </exception>
    public void Apply(IMatchEventsBatch batch);

    /// <summary>
    /// Starts a created match using its authoritative or replica behavior.
    /// </summary>
    /// <returns>
    /// An <see cref="ExecutedResult"/> for an authoritative match, or a <see cref="PreparedResult"/> for a replica.
    /// </returns>
    /// <remarks>
    /// An authoritative match has already applied the events returned in its result.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// The match has already started or is no longer in the created state.
    /// </exception>
    public IEngineResult Start();

    /// <summary>
    /// Validates and processes a command using the match's authoritative or replica behavior.
    /// </summary>
    /// <param name="command">
    /// The command to validate or execute.
    /// </param>
    /// <returns>
    /// The execution, preparation, or rejection result and its match version.
    /// </returns>
    /// <remarks>
    /// An authoritative match produces and applies events before returning <see cref="ExecutedResult"/>.
    /// A replica returns <see cref="PreparedResult"/> without applying the command's event.
    /// Failed validation returns <see cref="RejectedResult"/> without advancing the version.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// The command is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The command targets another match, the match is not running, or command validation is not configured.
    /// </exception>
    public IEngineResult Execute(ICommand command);
}
