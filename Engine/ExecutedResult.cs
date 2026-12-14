using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine;

/// <summary>
/// Carries the applied events from an authoritative operation.
/// </summary>
public sealed class ExecutedResult : IEngineResult
{
    /// <inheritdoc/>
    public MatchVersion MatchVersion { get; }

    /// <summary>
    /// Gets the ordered batch of domain events.
    /// </summary>
    public IMatchEventsBatch Batch { get; }

    /// <summary>
    /// Creates an <see cref="ExecutedResult"/>.
    /// </summary>
    /// <param name="batch">
    /// The ordered batch of domain events.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="batch"/> is <see langword="null"/>.
    /// </exception>
    public ExecutedResult(IMatchEventsBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch);
        Batch = batch;

        MatchVersion = batch.MatchVersion;
    }
}
