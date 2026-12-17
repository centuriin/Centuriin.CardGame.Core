using System.Collections;

namespace Centuriin.CardGame.Core.Engine.Models.Events;

/// <summary>
/// Holds recorded event batches in consecutive version order.
/// </summary>
public sealed class BatchesCollection : IEnumerable<IMatchEventsBatch>
{
    private readonly IReadOnlyList<IMatchEventsBatch> _batches;

    /// <summary>
    /// Gets the number of batches.
    /// </summary>
    public int Count => _batches.Count;

    /// <summary>
    /// Captures the batches in the supplied order.
    /// </summary>
    /// <param name="batches">
    /// The batches in ascending, consecutive version order.
    /// </param>
    /// <remarks>
    /// The first version is unrestricted. Subsequent changes to the supplied
    /// list do not affect the collection.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="batches"/> or an element is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A batch version does not immediately follow the preceding version.
    /// </exception>
    public BatchesCollection(IReadOnlyList<IMatchEventsBatch> batches)
    {
        ArgumentNullException.ThrowIfNull(batches);
        ValidateSequence(batches);

        _batches = batches;
    }

    public IMatchEventsBatch this[int index]
    {
        get => _batches[index];
    }

    /// <inheritdoc/>
    public IEnumerator<IMatchEventsBatch> GetEnumerator() => _batches.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static void ValidateSequence(IReadOnlyList<IMatchEventsBatch> batches)
    {
        if (batches
                .Zip(batches.Skip(1))
                .FirstOrDefault(x => x.Second.MatchVersion - x.First.MatchVersion != 1)
                is { } pair)
        {
            throw new InvalidOperationException(
                    $"Batch version {pair.First.MatchVersion.Value} must follow" +
                    $" version {pair.Second.MatchVersion.Value}.");
        }
    }
}
