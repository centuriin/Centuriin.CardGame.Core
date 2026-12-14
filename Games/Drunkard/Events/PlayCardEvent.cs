using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Drunkard.Events;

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
