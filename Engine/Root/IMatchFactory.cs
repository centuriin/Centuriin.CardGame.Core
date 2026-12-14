namespace Centuriin.CardGame.Core.Engine.Root;

/// <summary>
/// Creates authoritative games and replicas from match-scoped dependencies.
/// </summary>
public interface IMatchFactory
{
    public IMatch Create<TMatch>(MatchId matchId, GameTypeId typeId)
        where TMatch : IMatch;
}
