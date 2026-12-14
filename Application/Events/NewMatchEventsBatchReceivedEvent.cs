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
    /// Creates a <see cref="NewMatchEventsBatchReceivedEvent"/>.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="batch">
    /// The ordered batch of domain events.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="batch"/> is <see langword="null"/>.
    /// </exception>
    public NewMatchEventsBatchReceivedEvent(MatchId matchId, IMatchEventsBatch batch)
    {
        MatchId = matchId;

        ArgumentNullException.ThrowIfNull(batch);
        Batch = batch;
    }
}
