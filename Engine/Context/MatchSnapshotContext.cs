using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Context;

/// <summary>
/// Carries a snapshot associated with its match.
/// </summary>
public sealed class MatchSnapshotContext : IMatchSnapshotContext
{
    /// <inheritdoc/>
    public MatchId MatchId => Snapshot.MatchId;

    /// <inheritdoc/>
    public IMatchSnapshot Snapshot { get; }

    /// <summary>
    /// Initializes a context with the supplied snapshot.
    /// </summary>
    public MatchSnapshotContext(IMatchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Snapshot = snapshot;
    }
}
