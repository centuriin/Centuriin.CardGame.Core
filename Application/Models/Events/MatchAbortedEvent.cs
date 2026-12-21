using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Models.Events;

/// <summary>
/// Reports that a match has been aborted.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
/// <param name="MatchVersion">
/// The last fully applied batch version.
/// </param>
public sealed record class MatchAbortedEvent(
    MatchId MatchId,
    MatchVersion MatchVersion) : IMatchApplicationEvent;
