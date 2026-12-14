using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Drunkard.Events;

/// <summary>
/// Records a card's move from hand to table.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
/// <param name="PlayerId">
/// The entity identifier of the player who played the card.
/// </param>
/// <param name="CardId">
/// The identifier of the card that was played.
/// </param>
/// <param name="ZoneId">
/// The identifier of the player's destination table zone.
/// </param>
/// <param name="Position">
/// The card's position in the destination zone.
/// </param>
internal sealed record class CardPlayedEvent(
    MatchId MatchId,
    EntityId PlayerId,
    EntityId CardId,
    EntityId ZoneId,
    int Position = 0) : IMatchEvent;
