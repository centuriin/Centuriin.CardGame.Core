using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Drunkard.Events;

/// <summary>
/// Records a battle pair whose cards have equal ranks.
/// </summary>
/// <param name="MatchId">
/// The identifier of the associated match.
/// </param>
/// <param name="OpeningCardId">
/// The first card played in the pair.
/// </param>
/// <param name="ClosingCardId">
/// The second card played in the pair.
/// </param>
public sealed record class BattleDisputedEvent(
    MatchId MatchId,
    EntityId OpeningCardId,
    EntityId ClosingCardId) : IMatchEvent;
