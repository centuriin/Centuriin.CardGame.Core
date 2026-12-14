using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Engine.Models.Engine;

/// <summary>
/// Stores match metadata and independent entity copies.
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
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="typeId">
    /// The match type identifier.
    /// </param>
    /// <param name="gameStatus">
    /// The lifecycle status at the captured version.
    /// </param>
    /// <param name="version">
    /// The event-batch version at the time of capture.
    /// </param>
    /// <param name="lastEntityId">
    /// The most recently allocated entity identifier.
    /// </param>
    /// <param name="turns">
    /// The turn cycle and queue at the captured version.
    /// </param>
    /// <param name="entities">
    /// The source entities to copy into the snapshot.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="turns"/> or <paramref name="entities"/> is <see langword="null"/>.
    /// </exception>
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
    /// <param name="snapshot">
    /// The snapshot whose metadata and entities are copied.
    /// </param>
    /// <returns>
    /// A new snapshot with the same metadata and independent entity copies.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="snapshot"/> is <see langword="null"/>.
    /// </exception>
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
