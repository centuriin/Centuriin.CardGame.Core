using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Events.Domain;

/// <summary>
/// Identifies the player whose turn has started.
/// </summary>
/// <param name="MatchId">
/// The identifier of the associated match.
/// </param>
/// <param name="PlayerId">
/// The identifier of the player entity whose turn changed.
/// </param>
public sealed record class TurnStartedEvent(MatchId MatchId, EntityId PlayerId) : IMatchEvent;