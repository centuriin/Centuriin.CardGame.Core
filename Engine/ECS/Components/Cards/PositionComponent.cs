namespace Centuriin.CardGame.Core.Engine.ECS.Components.Cards;

/// <summary>
/// Records a card's position within its current zone. Lower values come first.
/// </summary>
/// <param name="Position">
/// The ordering value assigned by the match. Positions can have gaps as cards leave the zone.
/// </param>
public sealed record class PositionComponent(int Position) : ComponentBase;
