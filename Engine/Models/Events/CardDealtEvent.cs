using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Models.Events;

/// <summary>
/// Records a dealt card and its destination.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
/// <param name="CardId">
/// The identifier of the dealt card.
/// </param>
/// <param name="NewZoneId">
/// The destination zone identifier.
/// </param>
/// <param name="Position">
/// The position assigned to the card in the destination zone.
/// </param>
public sealed record class CardDealtEvent(
    MatchId MatchId,
    EntityId CardId,
    EntityId NewZoneId,
    int Position = 0) : IMatchEvent;