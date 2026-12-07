using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Root;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class GameSnapshotsRepository : IGameSnapshotsRepository
{
    private readonly ConcurrentDictionary<GameId, Snapshot> _snapshots = [];
    private readonly IGameDescriptionRepository _descriptionRepository;

    public GameSnapshotsRepository(IGameDescriptionRepository descriptionRepository)
    {
        ArgumentNullException.ThrowIfNull(descriptionRepository);
        _descriptionRepository = descriptionRepository;
    }

    /// <inheritdoc/>
    public Task AddAsync(
        GameId gameId,
        GameTypeId gameTypeId,
        IReadOnlyInitialStateContext stateContext,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(stateContext);

        token.ThrowIfCancellationRequested();

        var snapshot = new Snapshot(
            gameId,
            gameTypeId,
            GameStatus.Created,
            GameVersion.Default,
            stateContext.LastEntityId,
            new EntitiesCollection(
                stateContext.Entities.Select(entity => entity.Copy())));

        _snapshots[gameId] = snapshot;

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task AddOrUpdateSnapshotAsync(IGame game, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(game);

        token.ThrowIfCancellationRequested();

        var gameId = game.Id;
        var typeId = _snapshots.TryGetValue(gameId, out var previous)
            ? previous.TypeId
            : (await _descriptionRepository.FindAsync(gameId, token))?.GameTypeId
                ?? throw new InvalidOperationException($"Game type for game {gameId.Value} was not found.");

        var state = game.State;

        var entities = new EntitiesCollection(
            state.Entities.Select(entity => entity.Copy()));

        var lastEntityId = entities.MaxBy(entity => entity.Id)?.Id 
            ?? EntityId.Default;

        var snapshot = new Snapshot(
            gameId, 
            typeId, 
            state.Status, 
            game.Version, 
            lastEntityId, 
            entities);

        if (_snapshots.TryGetValue(gameId, out var current))
        {
            snapshot = snapshot with
            {
                TypeId = current.TypeId,
                LastEntityId = new(Math.Max(lastEntityId.Value, current.LastEntityId.Value))
            };
        }

        _snapshots[gameId] = snapshot;
    }

    /// <inheritdoc/>
    public Task<IGameSnapshot?> FindAsync(GameId gameId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        if (!_snapshots.TryGetValue(gameId, out var snapshot))
        {
            return Task.FromResult<IGameSnapshot?>(null);
        }

        var result = snapshot with
        {
            Entities = new EntitiesCollection(
                snapshot.Entities.Select(entity => entity.Copy()))
        };

        return Task.FromResult<IGameSnapshot?>(result);
    }

    private sealed record Snapshot(
        GameId GameId,
        GameTypeId TypeId,
        GameStatus GameStatus,
        GameVersion Version,
        EntityId LastEntityId,
        IReadOnlyEntitiesCollection Entities) : IGameSnapshot;
}
