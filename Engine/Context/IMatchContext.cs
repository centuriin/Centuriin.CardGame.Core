namespace Centuriin.CardGame.Core.Engine.Context;

/// <summary>
/// Associates loading or initialization data with a match.
/// </summary>
public interface IMatchContext
{
    /// <summary>
    /// Gets the identifier of the associated match.
    /// </summary>
    public MatchId MatchId { get; }
}