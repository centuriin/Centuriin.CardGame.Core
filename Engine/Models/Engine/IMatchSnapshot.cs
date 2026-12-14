using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Engine.Models.Engine;

/// <summary>
/// Exposes stored match metadata and entities for loading.
/// </summary>
public interface IMatchSnapshot
{
    /// <summary>
    /// Gets the match identifier.
    /// </summary>
    public MatchId MatchId { get; }

    /// <summary>
    /// Gets the saved match type identifier.
    /// </summary>
    public GameTypeId TypeId { get; }

    /// <summary>
    /// Gets the match status stored in the snapshot.
    /// </summary>
    public MatchStatus GameStatus { get; }

    /// <summary>
    /// Gets the event-batch version stored in the snapshot.
    /// </summary>
    public MatchVersion Version { get; }

    /// <summary>
    /// Gets the last allocated entity identifier.
    /// </summary>
    public EntityId LastEntityId { get; }

    /// <summary>
    /// Gets the saved turn cycle and queue.
    /// </summary>
    /// <remarks>
    /// Both arrays must be initialized, even when rules allow an empty queue.
    /// </remarks>
    public TurnOrder Turns { get; }

    /// <summary>
    /// Gets the captured entities, independent of the source match.
    /// </summary>
    public IReadOnlyEntitiesCollection Entities { get; }
}