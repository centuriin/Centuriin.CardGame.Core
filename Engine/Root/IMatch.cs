using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Root;

/// <summary>
/// Exposes match state and operations for authoritative matches and replicas.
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
    /// Gets the current match state without exposing editing operations.
    /// </summary>
    public IReadOnlyMatchState State { get; }

    /// <summary>
    /// Captures match state and copies its entities.
    /// </summary>
    /// <returns>
    /// A snapshot of the match metadata, turn order, allocator position, and entities.
    /// </returns>
    public IMatchSnapshot GetSnapshot();

    /// <summary>
    /// Restores a created match from its snapshot.
    /// </summary>
    /// <param name="snapshot">
    /// The saved match state, including initialized turn cycle and queue.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="snapshot"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The match is populated or outside the created state, the snapshot belongs
    /// to another match or type, or its turn order is missing or uninitialized.
    /// </exception>
    public void LoadSnapshot(IMatchSnapshot snapshot);

    /// <summary>
    /// Applies the next recorded event batch without producing successor events.
    /// </summary>
    /// <param name="batch">
    /// The ordered batch of domain events.
    /// </param>
    /// <remarks>
    /// The version must advance by one. A created match needs a
    /// <see cref="MatchStartedEvent"/> first.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="batch"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// An event targets another match, the batch skips or repeats a version, or the
    /// match is in a state that cannot accept the batch.
    /// </exception>
    public void Apply(IMatchEventsBatch batch);

    /// <summary>
    /// Starts a created match.
    /// </summary>
    /// <returns>
    /// An <see cref="ExecutedResult"/> with applied events for an authoritative
    /// match, or a <see cref="PreparedResult"/> for a replica.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The match has already started or is no longer in the created state.
    /// </exception>
    public IEngineResult Start();

    /// <summary>
    /// Validates and executes or prepares a command.
    /// </summary>
    /// <param name="command">
    /// The command to process.
    /// </param>
    /// <returns>
    /// An <see cref="ExecutedResult"/> with applied events, a
    /// <see cref="PreparedResult"/> for external execution, or a
    /// <see cref="RejectedResult"/> at the unchanged version.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="command"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The command targets another match, the match is not running, or command validation
    /// is not configured.
    /// </exception>
    public IEngineResult Execute(ICommand command);
}
