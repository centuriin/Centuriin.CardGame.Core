using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;

namespace Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;

/// <summary>
/// Records the rank of a card.
/// </summary>
/// <param name="Rank">
/// The card's rank.
/// </param>
public sealed record class RankComponent(CardRank Rank) : ComponentBase;