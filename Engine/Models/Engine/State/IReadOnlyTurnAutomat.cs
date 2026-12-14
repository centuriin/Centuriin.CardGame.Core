using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Models.Engine.State;

/// <summary>
/// Exposes the active player and the remaining turn queue.
/// </summary>
public interface IReadOnlyTurnAutomat
{
    /// <summary>
    /// Gets the active player's entity identifier.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The turn queue is empty.
    /// </exception>
    public EntityId ActivePlayer { get; }

    /// <summary>
    /// Gets whether the turn order repeats.
    /// </summary>
    public bool IsCycled { get; }

    /// <summary>
    /// Captures the repeating cycle and the remaining queue.
    /// </summary>
    /// <returns>
    /// The saved turn cycle and queue in their current order.
    /// </returns>
    public TurnOrder Capture();

    /// <summary>
    /// Enumerates queued turns from the active player onward.
    /// </summary>
    /// <returns>
    /// The currently queued player entity identifiers in turn order.
    /// </returns>
    public IEnumerable<EntityId> GetEnumerable();
}
