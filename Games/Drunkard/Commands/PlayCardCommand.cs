using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Drunkard.Commands;

/// <summary>
/// Requests a card play by a Drunkard participant.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
/// <param name="Actor">
/// The identifier of the player making the request.
/// </param>
public sealed record class PlayCardCommand(MatchId MatchId, PlayerId Actor) : ICommand
{
    /// <inheritdoc/>
    public IMatchEvent YieldMatchEvent() => new PlayCardEvent(MatchId, Actor);
}
