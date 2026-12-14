using System.ComponentModel;

using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Models.Engine.State;

/// <summary>
/// Stores mutable match status, entities, and the turn controller.
/// </summary>
public sealed class MatchState : IMatchState
{
    /// <inheritdoc/>
    public MatchStatus Status { get; private set; } = MatchStatus.Created;

    /// <inheritdoc/>
    public ITurnAutomat TurnAutomat { get; }

    /// <inheritdoc/>
    IReadOnlyTurnAutomat IReadOnlyMatchState.TurnAutomat => TurnAutomat;

    /// <inheritdoc/>
    public IEntitiesCollection Entities { get; } = new EntitiesCollection();

    /// <inheritdoc/>
    IReadOnlyEntitiesCollection IReadOnlyMatchState.Entities => Entities;

    /// <summary>
    /// Creates a <see cref="MatchState"/>.
    /// </summary>
    /// <param name="turnAutomat">
    /// The controller used to manage the turn queue.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="turnAutomat"/> is <see langword="null"/>.
    /// </exception>
    public MatchState(ITurnAutomat turnAutomat)
    {
        ArgumentNullException.ThrowIfNull(turnAutomat);
        TurnAutomat = turnAutomat;
    }

    /// <inheritdoc/>
    public void ChangeStatus(MatchStatus newStatus)
    {
        if (!Enum.IsDefined(newStatus))
        {
            throw new InvalidEnumArgumentException(
                nameof(newStatus),
                (int)newStatus,
                typeof(MatchStatus));
        }

        Status = newStatus;
    }
}