using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Root.State;

/// <summary>
/// Exposes stored match metadata and entities for loading.
/// </summary>
public interface IMatchSnapshot
{
    /// <summary>
    /// Gets the identifier of the associated match.
    /// </summary>
    public MatchId MatchId { get; }

    /// <summary>
    /// Gets the identifier of the match type stored in the snapshot.
    /// </summary>
    public GameTypeId TypeId { get; }

    /// <summary>
    /// Gets the match status stored in the snapshot.
    /// </summary>
    public MatchStatus GameStatus { get; }

    /// <summary>
    /// Gets the current match or snapshot version.
    /// </summary>
    public MatchVersion Version { get; }

    /// <summary>
    /// Gets the last allocated entity identifier.
    /// </summary>
    public EntityId LastEntityId { get; }

    /// <summary>
    /// Gets the turn cycle and remaining queue at the stored version.
    /// </summary>
    /// <remarks>
    /// The cycle and queue must both be initialized. A running match may have an empty queue
    /// if its rules allow it.
    /// </remarks>
    public TurnOrder Turns { get; }

    /// <summary>
    /// Gets the entities available at the stored version, independent of the source match.
    /// </summary>
    public IReadOnlyEntitiesCollection Entities { get; }
}