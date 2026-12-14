using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application.Events;

/// <summary>
/// Reports that an authoritative match has started and exposes its initial events.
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
    /// Initializes a new <see cref="MatchRunningEvent"/> instance.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match.
    /// </param>
    /// <param name="initialEventsBatch">
    /// The events produced during match startup.
    /// </param>
    public MatchRunningEvent(
        MatchId matchId,
        IMatchEventsBatch initialEventsBatch)
    {
        MatchId = matchId;

        ArgumentNullException.ThrowIfNull(initialEventsBatch);
        InitialEventsBatch = initialEventsBatch;
    }
}
