namespace Centuriin.CardGame.Core.Engine.Logic;

/// <summary>
/// Provides random selection and shuffling using the shared random generator.
/// </summary>
public sealed class DefaultRandomProvider : IRandomProvider
{
    private readonly Random _random = Random.Shared;

    /// <inheritdoc/>
    public T Pick<T>(IReadOnlyList<T> list)
    {
        ArgumentNullException.ThrowIfNull(list);

        return list[_random.Next(0, list.Count)];
    }

    /// <inheritdoc/>
    public IEnumerable<T> Shuffle<T>(IEnumerable<T> enumerable)
    {
        ArgumentNullException.ThrowIfNull(enumerable);

        return enumerable.Shuffle();
    }
}
