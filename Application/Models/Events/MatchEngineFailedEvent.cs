using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Models.Events;

/// <summary>
/// Reports an engine failure in a local match session.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
/// <param name="MatchVersion">
/// The session version at the time of failure.
/// </param>
/// <param name="SessionId">
/// The failed session's identifier.
/// </param>
/// <param name="Exception">
/// The original engine exception.
/// </param>
public sealed record class MatchEngineFailedEvent(
    MatchId MatchId,
    MatchVersion MatchVersion,
    MatchSessionId SessionId,
    EngineException Exception) : IMatchApplicationEvent;
