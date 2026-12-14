using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Events.Domain;

/// <summary>
/// Exposes the ordered events associated with one match version.
/// </summary>
public interface IMatchEventsBatch : IEnumerable<IMatchEvent>
{
    /// <summary>
    /// Gets the match version associated with this value.
    /// </summary>
    public MatchVersion MatchVersion { get; }

    /// <summary>
    /// Gets the domain events in application order.
    /// </summary>
    public IReadOnlyList<IMatchEvent> Events { get; }
}