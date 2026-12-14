using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application.Events;

/// <summary>
/// Reports authoritative startup and carries the initial events.
/// </summary>
public sealed class MatchRunningEvent : IMatchApplicationEvent
{
    /// <inheritdoc/>
    public MatchId MatchId { get; }

    /// <summary>
    /// Gets the events produced and applied during match startup.
    /// </summary>
    public IMatchEventsBatch InitialEventsBatch { get; }

    /// <inheritdoc/>
    public MatchVersion MatchVersion => InitialEventsBatch.MatchVersion;

    /// <summary>
    /// Creates a <see cref="MatchRunningEvent"/>.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="initialEventsBatch">
    /// The events produced during match startup.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="initialEventsBatch"/> is <see langword="null"/>.
    /// </exception>
    public MatchRunningEvent(
        MatchId matchId,
        IMatchEventsBatch initialEventsBatch)
    {
        MatchId = matchId;

        ArgumentNullException.ThrowIfNull(initialEventsBatch);
        InitialEventsBatch = initialEventsBatch;
    }
}
