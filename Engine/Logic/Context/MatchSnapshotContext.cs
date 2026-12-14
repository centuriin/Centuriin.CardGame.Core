using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Engine.Logic.Context;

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
    /// <param name="snapshot">
    /// The saved state used to initialize the associated match.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="snapshot"/> is <see langword="null"/>.
    /// </exception>
    public MatchSnapshotContext(IMatchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Snapshot = snapshot;
    }
}
