using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Engine.Events;

/// <summary>
/// Applies a recorded event without generating successor events.
/// </summary>
public interface IMatchEventApplier
{
    /// <summary>
    /// Applies a recorded event without producing successors.
    /// </summary>
    /// <param name="event">
    /// The event to process.
    /// </param>
    public void Apply(IMatchEvent @event);
}