using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Root.State;

/// <summary>
/// Captures game metadata and an independent copy of the supplied entities.
/// </summary>
public sealed class GameSnapshot : IGameSnapshot
{
    /// <inheritdoc/>
    public GameId GameId { get; }

    /// <inheritdoc/>
    public GameTypeId TypeId { get; }

    /// <inheritdoc/>
    public GameStatus GameStatus { get; }

    /// <inheritdoc/>
    public GameVersion Version { get; }

    /// <inheritdoc/>
    public EntityId LastEntityId { get; }

    /// <inheritdoc/>
    public TurnOrder Turns { get; }

    /// <inheritdoc/>
    public IReadOnlyEntitiesCollection Entities { get; }

    /// <summary>
    /// Captures the supplied metadata, turn order, and entity state.
    /// </summary>
    public GameSnapshot(
        GameId gameId,
        GameTypeId typeId,
        GameStatus gameStatus,
        GameVersion version,
        EntityId lastEntityId,
        TurnOrder turns,
        IEnumerable<EntityBase> entities)
    {
        ArgumentNullException.ThrowIfNull(turns);
        ArgumentNullException.ThrowIfNull(entities);

        GameId = gameId;
        TypeId = typeId;
        GameStatus = gameStatus;
        Version = version;
        LastEntityId = lastEntityId;
        Turns = turns;
        Entities = new EntitiesCollection(entities.Select(entity => entity.Copy()));
    }

    /// <summary>
    /// Captures an independent copy of an existing snapshot.
    /// </summary>
    public static GameSnapshot Copy(IGameSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        return new(
            snapshot.GameId,
            snapshot.TypeId,
            snapshot.GameStatus,
            snapshot.Version,
            snapshot.LastEntityId,
            snapshot.Turns,
            snapshot.Entities);
    }
}
