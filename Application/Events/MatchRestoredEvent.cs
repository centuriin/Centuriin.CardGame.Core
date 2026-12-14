using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application.Events;

/// <summary>
/// Reports the match version reached after applying restoration events.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
/// <param name="MatchVersion">
/// The operation's match version.
/// </param>
public sealed record class MatchRestoredEvent(MatchId MatchId, MatchVersion MatchVersion) : IMatchApplicationEvent;