namespace Centuriin.CardGame.Core.Engine.Models.Events;

/// <summary>
/// Triggers match-start systems on the authoritative match.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
public sealed record class MatchStartedEvent(MatchId MatchId) : IMatchEvent;