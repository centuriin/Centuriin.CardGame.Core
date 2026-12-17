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
    /// Validates the supplied batches in order.
    /// </summary>
    /// <param name="batches">
    /// The batches in ascending, consecutive version order.
    /// </param>
    /// <remarks>
    /// The first version is unrestricted.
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
        if (batches.Any(x => x is null))
        {
            throw new ArgumentNullException(nameof(batches));
        }

        if (batches
                .Zip(batches.Skip(1))
                .FirstOrDefault(x =>
                    x.Second.MatchVersion.Value - x.First.MatchVersion.Value != 1)
                is { First: not null } pair)
        {
            throw new InvalidOperationException(
                $"Batch version {pair.Second.MatchVersion.Value} must follow" +
                $" version {pair.First.MatchVersion.Value}.");
        }
    }
}
