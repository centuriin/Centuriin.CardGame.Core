using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Context;

/// <summary>
/// Provides the snapshot loaded for a game.
/// </summary>
public interface IGameSnapshotContext : IGameContext
{
    /// <summary>
    /// Gets the state of the game at the captured version.
    /// </summary>
    public IGameSnapshot Snapshot { get; }
}
