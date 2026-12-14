namespace Centuriin.CardGame.Core.Engine.Events.Domain;

/// <summary>
/// Requests a card play by a player.
/// </summary>
/// <param name="MatchId">
/// The identifier of the associated match.
/// </param>
/// <param name="PlayerId">
/// The entity identifier of the player playing a card.
/// </param>
public sealed record class PlayCardEvent(MatchId MatchId, PlayerId PlayerId) : IMatchEvent;
