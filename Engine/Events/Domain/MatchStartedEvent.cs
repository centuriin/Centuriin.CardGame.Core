namespace Centuriin.CardGame.Core.Engine.Events.Domain;

/// <summary>
/// Triggers match-start systems on the authoritative match.
/// </summary>
/// <param name="MatchId">
/// The match identifier.
/// </param>
public sealed record class MatchStartedEvent(MatchId MatchId) : IMatchEvent;