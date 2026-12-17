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
    public BatchesCollection Batches { get; }

    /// <summary>
    /// Creates a context for replaying recorded batches.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match being restored.
    /// </param>
    /// <param name="batches">
    /// The consecutive batches after the requested version, in application order.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="batches"/> is <see langword="null"/>.
    /// </exception>
    public MatchRestorationContext(MatchId matchId, BatchesCollection batches)
        : base(matchId)
    {
        ArgumentNullException.ThrowIfNull(batches);
        Batches = batches;
    }
}
