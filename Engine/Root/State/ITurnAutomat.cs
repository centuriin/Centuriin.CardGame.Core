using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Root.State;

/// <summary>
/// Controls the turn queue and its optional repeating player cycle.
/// </summary>
public interface ITurnAutomat : IReadOnlyTurnAutomat
{
    /// <summary>
    /// Restores the repeating cycle and the remaining queue.
    /// </summary>
    /// <param name="order">
    /// The saved cycle and queue. Both arrays must be initialized.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="order"/> is <see langword="null"/>.
    /// </exception>
    public void Restore(TurnOrder order);

    /// <summary>
    /// Stops repetition while preserving queued turns.
    /// </summary>
    public void DropCycle();

    /// <summary>
    /// Drops turns after the specified player's first queued turn.
    /// </summary>
    /// <param name="playerId">
    /// The player entity identifier whose following turns are removed.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// The specified player has no queued turn.
    /// </exception>
    public void DropQueueAfter(EntityId playerId);

    /// <summary>
    /// Advances the queue, refilling it from the cycle when needed.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The turn queue is empty.
    /// </exception>
    public void MoveNext();

    /// <summary>
    /// Replaces the cycle and resets the queue to match.
    /// </summary>
    /// <param name="playerIds">
    /// The player entity identifiers in the repeating turn order.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="playerIds"/> is <see langword="null"/>.
    /// </exception>
    public void SetCycle(IReadOnlyCollection<EntityId> playerIds);

    /// <summary>
    /// Inserts turns after the active turn or starts a queue.
    /// </summary>
    /// <param name="players">
    /// The player entity identifiers to insert after the active turn.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="players"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// No player identifiers were supplied.
    /// </exception>
    public void SetNext(params IReadOnlyCollection<EntityId> players);
}
