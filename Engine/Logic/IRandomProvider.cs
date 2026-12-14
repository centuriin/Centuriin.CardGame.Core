namespace Centuriin.CardGame.Core.Engine.Logic;

/// <summary>
/// Provides randomized ordering and selection.
/// </summary>
public interface IRandomProvider
{
    /// <summary>
    /// Returns the elements of a sequence in random order.
    /// </summary>
    /// <typeparam name="T">
    /// The type of the sequence elements.
    /// </typeparam>
    /// <param name="enumerable">
    /// The sequence to shuffle.
    /// </param>
    /// <returns>
    /// A sequence containing the source elements in random order.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="enumerable"/> is <see langword="null"/>.
    /// </exception>
    public IEnumerable<T> Shuffle<T>(IEnumerable<T> enumerable);

    /// <summary>
    /// Selects a random element from a nonempty list.
    /// </summary>
    /// <typeparam name="T">
    /// The type of the list elements.
    /// </typeparam>
    /// <param name="list">
    /// The nonempty list to select from.
    /// </param>
    /// <returns>
    /// The selected element.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="list"/> is <see langword="null"/>.
    /// </exception>
    public T Pick<T>(IReadOnlyList<T> list);
}
