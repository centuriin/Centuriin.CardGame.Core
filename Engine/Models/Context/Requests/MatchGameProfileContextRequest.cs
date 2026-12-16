namespace Centuriin.CardGame.Core.Engine.Models.Context.Requests;

public sealed class MatchGameProfileContextRequest : 
    MatchContextRequestBase<MatchGameProfileContext>
{
    public MatchGameProfileContextRequest(MatchId matchId) 
        : base(matchId) { }
}
