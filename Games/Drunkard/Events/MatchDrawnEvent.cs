using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Drunkard.Events;

/// <summary>
/// Records a completed match of Drunkard with no winner.
/// </summary>
/// <param name="MatchId">
/// The identifier of the completed match.
/// </param>
public sealed record class MatchDrawnEvent(MatchId MatchId) : IMatchEvent;
