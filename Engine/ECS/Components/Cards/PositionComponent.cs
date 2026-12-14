namespace Centuriin.CardGame.Core.Engine.ECS.Components.Cards;

/// <summary>
/// Records a card's position within its zone.
/// </summary>
/// <param name="Position">
/// Positions ascend and may have gaps after card removal.
/// </param>
public sealed record class PositionComponent(int Position) : ComponentBase;
