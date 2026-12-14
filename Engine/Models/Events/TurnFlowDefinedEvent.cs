using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Models.Events;

/// <summary>
/// Records the initial player turn order and whether it repeats.
/// </summary>
public sealed class TurnFlowDefinedEvent : IMatchEvent
{
    /// <inheritdoc/>
    public MatchId MatchId { get; }

    /// <summary>
    /// Gets the initial player entity identifiers in turn order.
    /// </summary>
    public IReadOnlyCollection<EntityId> InitialPlayerTurnsOrder { get; }

    /// <summary>
    /// Gets whether the turn order repeats.
    /// </summary>
    public bool IsCycled { get; }

    /// <summary>
    /// Creates a <see cref="TurnFlowDefinedEvent"/>.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="initialPlayerTurnsOrder">
    /// The initial player entity identifiers in turn order.
    /// </param>
    /// <param name="isCycled">
    /// Whether the player turn order should repeat.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="initialPlayerTurnsOrder"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="initialPlayerTurnsOrder"/> is empty.
    /// </exception>
    public TurnFlowDefinedEvent(
        MatchId matchId,
        IReadOnlyCollection<EntityId> initialPlayerTurnsOrder,
        bool isCycled)
    {
        MatchId = matchId;

        ArgumentNullException.ThrowIfNull(initialPlayerTurnsOrder);

        if (initialPlayerTurnsOrder.Count == 0)
        {
            throw new ArgumentException(
                "Initial player turns order can't be empty.",
                nameof(initialPlayerTurnsOrder));
        }
        InitialPlayerTurnsOrder = initialPlayerTurnsOrder;

        IsCycled = isCycled;
    }
}