namespace Centuriin.CardGame.Core.Engine.ECS.Components.Cards;

/// <summary>
/// Records a card's position within its zone.
/// </summary>
/// <param name="Position">
/// Lower values come first. Gaps can remain after a card leaves.
/// </param>
public sealed record class PositionComponent(int Position) : ComponentBase;
