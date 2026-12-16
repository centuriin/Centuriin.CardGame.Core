namespace Centuriin.CardGame.Core.Engine.Models.Context.Requests;

public sealed class MatchRestorationContextRequest : 
    MatchContextRequestBase<MatchRestorationContext>
{
    public MatchRestorationContextRequest(MatchId matchId) 
        : base(matchId) { }
}
