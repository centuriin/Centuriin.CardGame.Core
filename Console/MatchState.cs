using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Console;

internal sealed class MatchState
{
    private readonly MatchId _gameId;
    private readonly MatchStatus _status;
    private readonly MatchVersion _version;
    private readonly bool _isCycled;
    private readonly EntityId? _activePlayer;
    private readonly TurnOrder _turnOrder;
    private readonly EntityBase[] _entities;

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
