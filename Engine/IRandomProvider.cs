namespace Centuriin.CardGame.Core.Engine;

/// <summary>
/// Describes random provider.
/// </summary>
public interface IRandomProvider
{
    /// <summary>
    /// Returns shuffled enumeration.
    /// </summary>
    /// <typeparam name="T">
    /// Type of enumeration elements.
    /// </typeparam>
    /// <param name="enumerable">
    /// Original enumeration.
    /// </param>
    /// <returns>
    /// Shuffled enumeration.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// When <paramref name="enumerable"/> was <see langword="null"/>.
    /// </exception>
    public IEnumerable<T> Shuffle<T>(IEnumerable<T> enumerable);

    /// <summary>
    /// Picks random element from list.
    /// </summary>
    /// <typeparam name="T">
    /// Element type.
    /// </typeparam>
    /// <param name="list">
    /// List of elements.
    /// </param>
    /// <returns>
    /// Picked element.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// When <paramref name="list"/> was <see langword="null"/>.
    /// </exception>
    public T Pick<T>(IReadOnlyList<T> list);
}
