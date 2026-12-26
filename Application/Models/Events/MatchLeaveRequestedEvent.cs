using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Models.Events;

/// <summary>
/// Requests that the replica leave the match after a local engine failure.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
/// <param name="MatchVersion">
/// The replica's match version at the time of failure.
/// </param>
public sealed record class MatchLeaveRequestedEvent(
    MatchId MatchId,
    MatchVersion MatchVersion) : IMatchApplicationEvent;
