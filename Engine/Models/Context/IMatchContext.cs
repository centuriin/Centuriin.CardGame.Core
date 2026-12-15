namespace Centuriin.CardGame.Core.Engine.Models.Context;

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