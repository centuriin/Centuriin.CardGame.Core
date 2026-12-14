using System.Collections;

using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Events;

/// <summary>
/// Stores an ordered list of domain events and its match version.
/// </summary>
internal sealed class MatchEventsBatch : IMatchEventsBatch
{
    /// <inheritdoc/>
    public MatchVersion MatchVersion { get; }

    /// <inheritdoc/>
    public IReadOnlyList<IMatchEvent> Events { get; }

    /// <summary>
    /// Initializes a new <see cref="MatchEventsBatch"/> instance.
    /// </summary>
    /// <param name="currentGameVersion">
    /// The version assigned to the event batch.
    /// </param>
    /// <param name="events">
    /// The domain events in application order.
    /// </param>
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
