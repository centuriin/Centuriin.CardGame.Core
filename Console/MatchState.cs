using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Console;

internal sealed class MatchState
{
    private readonly GameId _gameId;
    private readonly GameStatus _status;
    private readonly GameVersion _version;
    private readonly bool _isCycled;
    private readonly EntityId? _activePlayer;
    private readonly TurnOrder _turnOrder;
    private readonly MatchEntityState[] _entities;

    public MatchState(IGameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        var state = session.State;
        _gameId = session.GameId;
        _status = state.Status;
        _version = session.Version;

        var turns = state.TurnAutomat;
        _isCycled = turns.IsCycled;
        _turnOrder = turns.Capture();
        _activePlayer = _turnOrder.Queue.Length == 0 ? null : turns.ActivePlayer;

        _entities = state.Entities
            .OrderBy(entity => entity.Id)
            .Select(MatchEntityState.Capture)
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
        && _entities.Zip(other._entities, (left, right) => left.HasSameValues(right)).All(equal => equal);
}
