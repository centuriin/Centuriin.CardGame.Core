namespace Centuriin.CardGame.Core.Engine.Models.Context.Requests;

/// <summary>
/// Requests the configuration profile and snapshot for a match.
/// </summary>
public sealed class MatchLoadingContextRequest : MatchContextRequestBase<MatchLoadingContext>
{
    /// <summary>
    /// Creates a request to load a match.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match to load.
    /// </param>
    public MatchLoadingContextRequest(MatchId matchId)
        : base(matchId)
    {
    }
}
