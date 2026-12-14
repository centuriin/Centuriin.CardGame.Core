using System.Collections;

using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Events;

/// <summary>
/// Pairs ordered events with their match version.
/// </summary>
internal sealed class MatchEventsBatch : IMatchEventsBatch
{
    /// <inheritdoc/>
    public MatchVersion MatchVersion { get; }

    /// <inheritdoc/>
    public IReadOnlyList<IMatchEvent> Events { get; }

    /// <summary>
    /// Creates a <see cref="MatchEventsBatch"/>.
    /// </summary>
    /// <param name="currentGameVersion">
    /// The version assigned to the event batch.
    /// </param>
    /// <param name="events">
    /// The domain events in application order.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="events"/> is <see langword="null"/>.
    /// </exception>
    public MatchEventsBatch(MatchVersion currentGameVersion, IReadOnlyList<IMatchEvent> events)
    {
        MatchVersion = currentGameVersion;

        ArgumentNullException.ThrowIfNull(events);
        Events = events;
    }

    /// <inheritdoc/>
    public IEnumerator<IMatchEvent> GetEnumerator() => Events.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
