using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Events.Domain;

/// <summary>
/// Records the card and destination zone selected by a dealing system.
/// </summary>
/// <param name="MatchId">
/// The identifier of the associated match.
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