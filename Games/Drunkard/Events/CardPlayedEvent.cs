using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Drunkard.Events;

internal sealed record class CardPlayedEvent(
    GameId GameId,
    EntityId PlayerId,
    EntityId CardId,
    EntityId ZoneId,
    int Position = 0) : IGameEvent;
