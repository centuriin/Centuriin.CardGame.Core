namespace Centuriin.CardGame.Core.Engine.Context;

/// <summary>
/// Associates loading or initialization data with a match.
/// </summary>
public interface IMatchContext
{
    /// <summary>
    /// Gets the match identifier.
    /// </summary>
    public MatchId MatchId { get; }
}