using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Drunkard.Events;

/// <summary>
/// Records cards moved from discard to hand.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
/// <param name="HandId">
/// The destination hand.
/// </param>
/// <param name="CardIds">
/// The card identifiers in order from the earliest discard to the latest.
/// </param>
internal sealed record class HandRefilledEvent(
    MatchId MatchId,
    EntityId HandId,
    IReadOnlyCollection<EntityId> CardIds) : IMatchEvent;
