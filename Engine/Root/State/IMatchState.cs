using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Root.State;

/// <summary>
/// Exposes match state that domain event consumers may modify.
/// </summary>
public interface IMatchState : IReadOnlyMatchState
{
    /// <inheritdoc cref="IReadOnlyMatchState.TurnAutomat"/>
    /// <remarks>
    /// This view also exposes turn queue editing operations.
    /// </remarks>
    public new ITurnAutomat TurnAutomat { get; }

    /// <inheritdoc cref="IReadOnlyMatchState.Entities"/>
    /// <remarks>
    /// This view also exposes entity and component editing operations.
    /// </remarks>
    public new IEntitiesCollection Entities { get; }

    /// <summary>
    /// Assigns a defined match lifecycle status.
    /// </summary>
    /// <param name="newStatus">
    /// The match status to assign.
    /// </param>
    public void ChangeStatus(MatchStatus newStatus);
}
