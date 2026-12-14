using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Drunkard.Events;

/// <summary>
/// Records the winner of a completed match of Drunkard.
/// </summary>
/// <param name="MatchId">
/// The identifier of the completed match.
/// </param>
/// <param name="WinnerId">
/// The entity identifier of the winning participant.
/// </param>
public sealed record class MatchWonEvent(MatchId MatchId, EntityId WinnerId) : IMatchEvent;
