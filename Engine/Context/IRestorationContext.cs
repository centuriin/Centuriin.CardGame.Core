using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Engine.Context;

/// <summary>
/// Provides ordered event batches to replay during match restoration.
/// </summary>
public interface IRestorationContext : IMatchContext
{
    /// <summary>
    /// Gets the recorded event batches to apply in order.
    /// </summary>
    public IReadOnlyList<IMatchEventsBatch> Batches { get; }
}