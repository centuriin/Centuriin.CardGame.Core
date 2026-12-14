using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Events.Domain;

/// <summary>
/// Records the end of a player's turn.
/// </summary>
/// <param name="MatchId">
/// The identifier of the associated match.
/// </param>
/// <param name="PlayerId">
/// The identifier of the player entity whose turn changed.
/// </param>
public sealed record class TurnEndedEvent(MatchId MatchId, EntityId PlayerId) : IMatchEvent;