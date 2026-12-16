namespace Centuriin.CardGame.Core.Engine.Models.Context;

public abstract class MatchContextBase : IMatchContext
{
    /// <inheritdoc/>
    public MatchId MatchId { get; }

    protected MatchContextBase(MatchId matchId)
    {
        MatchId = matchId;
    }
}