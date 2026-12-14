using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Console;

/// <summary>
/// Captures match values for the console restoration check.
/// </summary>
/// <remarks>
/// Retains the current entity instances for comparison.
/// </remarks>
internal sealed class MatchState
{
    private readonly MatchId _gameId;
    private readonly MatchStatus _status;
    private readonly MatchVersion _version;
    private readonly bool _isCycled;
    private readonly EntityId? _activePlayer;
    private readonly TurnOrder _turnOrder;
    private readonly EntityBase[] _entities;

    /// <summary>
    /// Creates a <see cref="MatchState"/>.
    /// </summary>
    /// <param name="session">
    /// The match session whose current values are captured.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="session"/> is <see langword="null"/>.
    /// </exception>
    public MatchState(IMatchSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        var state = session.State;
        _gameId = session.MatchId;
        _status = state.Status;
        _version = session.Version;

        var turns = state.TurnAutomat;
        _isCycled = turns.IsCycled;
        _turnOrder = turns.Capture();
        _activePlayer = _turnOrder.Queue.Length == 0 ? null : turns.ActivePlayer;

        _entities = state.Entities
            .OrderBy(entity => entity.Id)
            .ToArray();
    }

    /// <summary>
    /// Compares match metadata, turn order, and entity values.
    /// </summary>
    /// <param name="other">
    /// The captured match values to compare with this instance.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if all captured values match.
    /// Otherwise, <see langword="false"/>.
    /// </returns>
    public bool HasSameValues(MatchState other) =>
        _gameId == other._gameId
        && _status == other._status
        && _version == other._version
        && _isCycled == other._isCycled
        && _activePlayer == other._activePlayer
        && _turnOrder.Cycle.SequenceEqual(other._turnOrder.Cycle)
        && _turnOrder.Queue.SequenceEqual(other._turnOrder.Queue)
        && _entities.Length == other._entities.Length
        && _entities
            .Zip(other._entities, (left, right) => left.HasSameComponents(right))
            .All(equal => equal);
}
