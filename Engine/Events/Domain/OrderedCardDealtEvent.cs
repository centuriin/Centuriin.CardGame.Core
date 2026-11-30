using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Events.Domain;

/// <summary>
/// Records a dealt card, its destination zone, and its position in that zone.
/// </summary>
/// <param name="GameId">
/// The identifier of the associated game.
/// </param>
/// <param name="CardId">
/// The entity identifier of the dealt card.
/// </param>
/// <param name="NewZoneId">
/// The destination zone identifier.
/// </param>
/// <param name="Position">
/// The position assigned to the card in the destination zone.
/// </param>
public sealed record class OrderedCardDealtEvent(
    GameId GameId,
    EntityId CardId,
    EntityId NewZoneId,
    int Position) : IGameEvent;
