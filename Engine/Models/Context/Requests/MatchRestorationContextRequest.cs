namespace Centuriin.CardGame.Core.Engine.Models.Context.Requests;

/// <summary>
/// Requests the recorded batches after a match's current version.
/// </summary>
public sealed class MatchRestorationContextRequest :
    MatchContextRequestBase<MatchRestorationContext>
{
    /// <summary>
    /// Gets the exclusive lower bound for the batch version.
    /// </summary>
    public MatchVersion AfterVersion { get; }

    /// <summary>
    /// Creates a request to read match history.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match whose history is requested.
    /// </param>
    /// <param name="afterVersion">
    /// The last applied version, or <see cref="MatchVersion.Default"/> to read
    /// from the start.
    /// </param>
    public MatchRestorationContextRequest(MatchId matchId, MatchVersion afterVersion)
        : base(matchId)
    {
        AfterVersion = afterVersion;
    }
}
