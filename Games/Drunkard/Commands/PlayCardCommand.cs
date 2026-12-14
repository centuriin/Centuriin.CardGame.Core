using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Drunkard.Commands;

/// <summary>
/// Requests a card play by a Drunkard participant.
/// </summary>
/// <param name="MatchId">
/// The identifier of the associated match.
/// </param>
/// <param name="Actor">
/// The identifier of the player making the request.
/// </param>
public sealed record class PlayCardCommand(MatchId MatchId, PlayerId Actor) : ICommand
{
    /// <inheritdoc/>
    public IMatchEvent YieldGameEvent() => new PlayCardEvent(MatchId, Actor);
}
