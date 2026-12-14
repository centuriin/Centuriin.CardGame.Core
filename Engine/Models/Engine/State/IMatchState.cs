using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Models.Engine.State;

/// <summary>
/// Exposes match state that domain event consumers may modify.
/// </summary>
public interface IMatchState : IReadOnlyMatchState
{
    /// <inheritdoc cref="IReadOnlyMatchState.TurnAutomat"/>
    /// <remarks>
    /// Allows turn queue edits.
    /// </remarks>
    public new ITurnAutomat TurnAutomat { get; }

    /// <inheritdoc cref="IReadOnlyMatchState.Entities"/>
    /// <remarks>
    /// Allows entity and component edits.
    /// </remarks>
    public new IEntitiesCollection Entities { get; }

    /// <summary>
    /// Assigns a defined match lifecycle status.
    /// </summary>
    /// <param name="newStatus">
    /// The match status to assign.
    /// </param>
    /// <exception cref="System.ComponentModel.InvalidEnumArgumentException">
    /// <paramref name="newStatus"/> is outside the defined match statuses.
    /// </exception>
    public void ChangeStatus(MatchStatus newStatus);
}
