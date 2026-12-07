using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Root;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Console;

internal sealed class GameSnapshotRepo : IGameSnapshotsRepository
{
    private GameId _gameId;
    private GameTypeId _typeId;
    private MatchEntityState[]? _initialEntities;

    public Task AddAsync(
        GameId gameId,
        GameTypeId gameTypeId,
        IReadOnlyInitialStateContext stateContext,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(stateContext);
        token.ThrowIfCancellationRequested();

        _initialEntities = stateContext.Entities.Select(MatchEntityState.Capture).ToArray();
        _gameId = gameId;
        _typeId = gameTypeId;

        return Task.CompletedTask;
    }

    public Task AddOrUpdateSnapshotAsync(IGame game, CancellationToken token) => throw new NotImplementedException();

    public Task<IGameSnapshot?> FindAsync(GameId gameId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        if (_initialEntities is null || gameId != _gameId)
        {
            return Task.FromResult<IGameSnapshot?>(null);
        }

        var entities = new EntitiesCollection(_initialEntities.Select(entity => entity.CreateEntity()));

        return Task.FromResult<IGameSnapshot?>(new Snapshot(_gameId, _typeId, entities));
    }

    private sealed record Snapshot(
        GameId GameId,
        GameTypeId TypeId,
        IReadOnlyEntitiesCollection Entities) : IGameSnapshot
    {
        public GameStatus GameStatus => GameStatus.Created;

        public GameVersion Version => GameVersion.Default;

        public EntityId LastEntityId => Entities.MaxBy(entity => entity.Id)?.Id ?? EntityId.Default;
    }
}
