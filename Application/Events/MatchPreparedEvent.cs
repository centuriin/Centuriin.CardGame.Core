using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application.Events;

/// <summary>
/// Reports a replica's readiness to receive authoritative events.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
/// <param name="MatchVersion">
/// The operation's match version.
/// </param>
public sealed record class MatchPreparedEvent(MatchId MatchId, MatchVersion MatchVersion) :
    IMatchApplicationEvent;