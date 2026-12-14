using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.Events;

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
    /// <exception cref="ArgumentNullException">
    /// <paramref name="event"/> is <see langword="null"/>.
    /// </exception>
    public void Apply(IMatchEvent @event);
}