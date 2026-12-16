namespace Centuriin.CardGame.Core.Engine.Models.Context.Requests;

public sealed class MatchSnapshotContextRequest : 
    MatchContextRequestBase<MatchSnapshotContext>
{
    public MatchSnapshotContextRequest(MatchId matchId) 
        : base(matchId) { }
}
