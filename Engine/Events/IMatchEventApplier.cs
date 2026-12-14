using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Engine.Events;

/// <summary>
/// Applies a recorded event without generating successor events.
/// </summary>
public interface IMatchEventApplier
{
    /// <summary>
    /// Applies a recorded event to match state without producing successor events.
    /// </summary>
    /// <param name="event">
    /// The domain or application event to process.
    /// </param>
    public void Apply(IMatchEvent @event);
}