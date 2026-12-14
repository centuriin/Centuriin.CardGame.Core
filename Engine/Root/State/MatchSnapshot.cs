using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Root.State;

/// <summary>
/// Captures match metadata and an independent copy of the supplied entities.
/// </summary>
public sealed class MatchSnapshot : IMatchSnapshot
{
    /// <inheritdoc/>
    public MatchId MatchId { get; }

    /// <inheritdoc/>
    public GameTypeId TypeId { get; }

    /// <inheritdoc/>
    public MatchStatus GameStatus { get; }

    /// <inheritdoc/>
    public MatchVersion Version { get; }

    /// <inheritdoc/>
    public EntityId LastEntityId { get; }

    /// <inheritdoc/>
    public TurnOrder Turns { get; }

    /// <inheritdoc/>
    public IReadOnlyEntitiesCollection Entities { get; }

    /// <summary>
    /// Captures the supplied metadata, turn order, and entity state.
    /// </summary>
    public MatchSnapshot(
        MatchId matchId,
        GameTypeId typeId,
        MatchStatus gameStatus,
        MatchVersion version,
        EntityId lastEntityId,
        TurnOrder turns,
        IEnumerable<EntityBase> entities)
    {
        ArgumentNullException.ThrowIfNull(turns);
        ArgumentNullException.ThrowIfNull(entities);

        MatchId = matchId;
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
    public static MatchSnapshot Copy(IMatchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        return new(
            snapshot.MatchId,
            snapshot.TypeId,
            snapshot.GameStatus,
            snapshot.Version,
            snapshot.LastEntityId,
            snapshot.Turns,
            snapshot.Entities);
    }
}
