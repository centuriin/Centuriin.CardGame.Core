using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application.Events;

/// <summary>
/// Carries a batch received from an external match authority.
/// </summary>
public sealed class NewMatchEventsBatchReceivedEvent : IMatchApplicationEvent
{
    /// <inheritdoc/>
    public MatchId MatchId { get; }

    /// <inheritdoc/>
    public MatchVersion MatchVersion => Batch.MatchVersion;

    /// <summary>
    /// Gets the ordered batch of domain events.
    /// </summary>
    public IMatchEventsBatch Batch { get; }

    /// <summary>
    /// Initializes a new <see cref="NewMatchEventsBatchReceivedEvent"/> instance.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match.
    /// </param>
    /// <param name="batch">
    /// The ordered batch of domain events.
    /// </param>
    public NewMatchEventsBatchReceivedEvent(MatchId matchId, IMatchEventsBatch batch)
    {
        MatchId = matchId;

        ArgumentNullException.ThrowIfNull(batch);
        Batch = batch;
    }
}
