using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Engine.Models.Context;

/// <summary>
/// Provides the snapshot loaded for a match.
/// </summary>
public sealed class MatchSnapshotContext : MatchContextBase
{
    /// <summary>
    /// Gets the state of the match at the captured version.
    /// </summary>
    public IMatchSnapshot Snapshot { get; }

    public MatchSnapshotContext(IMatchSnapshot snapshot)
        : base(snapshot?.MatchId ?? throw  new ArgumentNullException(nameof(snapshot)))
    {
        Snapshot = snapshot;
    }
}
