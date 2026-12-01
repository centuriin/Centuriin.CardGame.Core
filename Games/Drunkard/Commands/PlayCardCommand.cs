using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Drunkard.Commands;

/// <summary>
/// Requests a card play by a Drunkard participant.
/// </summary>
/// <param name="GameId">
/// The identifier of the associated game.
/// </param>
/// <param name="Actor">
/// The identifier of the player making the request.
/// </param>
public sealed record class PlayCardCommand(GameId GameId, PlayerId Actor) : ICommand
{
    /// <inheritdoc/>
    public IGameEvent YieldGameEvent() => new PlayCardEvent(GameId, Actor);
}
