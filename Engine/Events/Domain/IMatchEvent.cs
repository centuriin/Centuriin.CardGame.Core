namespace Centuriin.CardGame.Core.Engine.Events.Domain;

/// <summary>
/// Identifies the match associated with a domain event.
/// </summary>
public interface IMatchEvent
{
    /// <summary>
    /// Gets the match identifier.
    /// </summary>
    public MatchId MatchId { get; }
}
