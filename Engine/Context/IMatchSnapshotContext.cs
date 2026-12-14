using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Context;

/// <summary>
/// Provides the snapshot loaded for a match.
/// </summary>
public interface IMatchSnapshotContext : IMatchContext
{
    /// <summary>
    /// Gets the state of the match at the captured version.
    /// </summary>
    public IMatchSnapshot Snapshot { get; }
}
