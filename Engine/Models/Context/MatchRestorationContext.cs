using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Models.Context;

/// <summary>
/// Provides ordered event batches to replay during match restoration.
/// </summary>
public sealed class MatchRestorationContext : MatchContextBase
{
    /// <summary>
    /// Gets the recorded event batches to apply in order.
    /// </summary>
    public IReadOnlyList<IMatchEventsBatch> Batches { get; }

    public MatchRestorationContext(
        MatchId matchId,
        IReadOnlyList<IMatchEventsBatch> batches)
        : base(matchId)
    {
        ArgumentNullException.ThrowIfNull(batches);
        Batches = batches;
    }
}