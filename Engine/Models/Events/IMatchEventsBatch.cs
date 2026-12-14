namespace Centuriin.CardGame.Core.Engine.Models.Events;

/// <summary>
/// Exposes the ordered events associated with one match version.
/// </summary>
public interface IMatchEventsBatch : IEnumerable<IMatchEvent>
{
    /// <summary>
    /// Gets the associated match version.
    /// </summary>
    public MatchVersion MatchVersion { get; }

    /// <summary>
    /// Gets the domain events in application order.
    /// </summary>
    public IReadOnlyList<IMatchEvent> Events { get; }
}