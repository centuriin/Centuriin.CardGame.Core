namespace Centuriin.CardGame.Core.Engine.Models.Context.Requests;

public abstract class MatchContextRequestBase<TContext> : IMatchContextRequest<TContext>
    where TContext : IMatchContext
{
    /// <inheritdoc/>
    public MatchId MatchId { get; }

    protected MatchContextRequestBase(MatchId matchId)
    {
        MatchId = matchId;
    }
}
