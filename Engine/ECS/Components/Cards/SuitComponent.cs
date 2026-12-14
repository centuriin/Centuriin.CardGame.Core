using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;

namespace Centuriin.CardGame.Core.Engine.ECS.Components.Cards;

/// <summary>
/// Records the suit of a card.
/// </summary>
/// <param name="Suit">
/// The card's suit.
/// </param>
public sealed record class SuitComponent(CardSuit Suit) : ComponentBase;