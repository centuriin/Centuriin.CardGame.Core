using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Root.State;

/// <summary>
/// Exposes stored game metadata and entities for loading.
/// </summary>
public interface IGameSnapshot
{
    /// <summary>
    /// Gets the identifier of the associated game.
    /// </summary>
    public GameId GameId { get; }

    /// <summary>
    /// Gets the identifier of the game type stored in the snapshot.
    /// </summary>
    public GameTypeId TypeId { get; }

    /// <summary>
    /// Gets the game status stored in the snapshot.
    /// </summary>
    public GameStatus GameStatus { get; }

    /// <summary>
    /// Gets the current game or snapshot version.
    /// </summary>
    public GameVersion Version { get; }

    /// <summary>
    /// Gets the last allocated entity identifier.
    /// </summary>
    public EntityId LastEntityId { get; }

    /// <summary>
    /// Gets the turn cycle and remaining queue at the stored version.
    /// </summary>
    /// <remarks>
    /// The cycle and queue must both be initialized. A running game may have an empty queue
    /// if its rules allow it.
    /// </remarks>
    public TurnOrder Turns { get; }

    /// <summary>
    /// Gets the entities available at the stored version, independent of the source game.
    /// </summary>
    public IReadOnlyEntitiesCollection Entities { get; }
}