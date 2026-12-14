using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Drunkard.Events;

internal sealed record class BattleResolvedEvent(
    MatchId MatchId,
    EntityId OpeningCardId,
    EntityId ClosingCardId,
    EntityId WinnerId,
    EntityId LoserId,
    EntityId DiscardId,
    int FirstPosition) : IMatchEvent;
