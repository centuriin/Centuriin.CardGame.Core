using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Drunkard.Events;

/// <summary>
/// Records a completed game of Drunkard with no winner.
/// </summary>
/// <param name="GameId">
/// The identifier of the completed game.
/// </param>
public sealed record class GameDrawnEvent(GameId GameId) : IGameEvent;
