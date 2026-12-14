using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Models.Events;

/// <summary>
/// Records the end of a player's turn.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
/// <param name="PlayerId">
/// The player entity identifier.
/// </param>
public sealed record class TurnEndedEvent(MatchId MatchId, EntityId PlayerId) : IMatchEvent;