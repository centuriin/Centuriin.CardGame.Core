namespace Centuriin.CardGame.Core.Engine.Events.Domain;

/// <summary>
/// Requests a card play by a player.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
/// <param name="PlayerId">
/// The external identifier of the player requesting the card play.
/// </param>
public sealed record class PlayCardEvent(MatchId MatchId, PlayerId PlayerId) : IMatchEvent;
