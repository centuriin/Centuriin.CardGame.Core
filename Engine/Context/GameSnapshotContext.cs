using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Context;

/// <summary>
/// Carries a snapshot associated with its game.
/// </summary>
public sealed class GameSnapshotContext : IGameSnapshotContext
{
    /// <inheritdoc/>
    public GameId GameId => Snapshot.GameId;

    /// <inheritdoc/>
    public IGameSnapshot Snapshot { get; }

    /// <summary>
    /// Initializes a context with the supplied snapshot.
    /// </summary>
    public GameSnapshotContext(IGameSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Snapshot = snapshot;
    }
}
