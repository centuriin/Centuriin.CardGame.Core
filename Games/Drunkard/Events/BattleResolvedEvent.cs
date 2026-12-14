using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Drunkard.Events;

/// <summary>
/// Records a battle win and its award destination.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
/// <param name="OpeningCardId">
/// The first card in the decisive pair.
/// </param>
/// <param name="ClosingCardId">
/// The second card in the decisive pair.
/// </param>
/// <param name="WinnerId">
/// The entity identifier of the winning player.
/// </param>
/// <param name="LoserId">
/// The entity identifier of the losing player.
/// </param>
/// <param name="DiscardId">
/// The winner's discard zone.
/// </param>
/// <param name="FirstPosition">
/// The starting position for the awarded cards in the winner's discard.
/// </param>
internal sealed record class BattleResolvedEvent(
    MatchId MatchId,
    EntityId OpeningCardId,
    EntityId ClosingCardId,
    EntityId WinnerId,
    EntityId LoserId,
    EntityId DiscardId,
    int FirstPosition) : IMatchEvent;
